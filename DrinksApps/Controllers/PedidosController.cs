using DrinksApps.Data;
using DrinksApps.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DrinksApps.Services;

public class PedidosController : Controller
{
    private readonly AppDbContext _context;
    private readonly PushService _push;

    public PedidosController(AppDbContext context, PushService push)
    {
        _context = context;
        _push = push;
    }

    // GET: Pedidos
    public async Task<IActionResult> Index()
    {
        var usuarioId = HttpContext.Session.GetInt32("UsuarioId");

        if (EhAdministrador())
        {
            // Administrador vê todos os pedidos
            var pedidos = await _context.Pedidos
                .Include(p => p.Usuario)
                .OrderByDescending(p => p.DataPedido)
                .ToListAsync();

            return View(pedidos);
        }

        if (!usuarioId.HasValue)
            return RedirectToAction("Index", "Login");

        // Cliente vê somente os próprios pedidos
        var meusPedidos = await _context.Pedidos
            .Include(p => p.Usuario)
            .Where(p => p.UsuarioId == usuarioId.Value)
            .OrderByDescending(p => p.DataPedido)
            .ToListAsync();

        return View(meusPedidos);
    }

    // GET: Pedidos/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var pedido = await _context.Pedidos
            .Include(p => p.Usuario)
            .Include(p => p.ItensPedidos)
                .ThenInclude(i => i.Produto) // carrega o produto de cada item
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        if (!UsuarioPodeAcessarPedido(pedido))
            return RedirectToAction(nameof(Index));

        return View(pedido);
    }

    // GET: Pedidos/Create
    public IActionResult Create()
    {
        ViewBag.Usuarios = new SelectList(_context.Usuarios, "Id", "Nome");
        return View();
    }

    // POST: Pedidos/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("DataPedido,ValorTotal,Status,UsuarioId,ItensPedidos")] Pedido pedido)
    {
        if (!EhAdministrador())
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (!usuarioId.HasValue)
                return RedirectToAction("Index", "Login");

            // Cliente não escolhe o dono nem o status do pedido
            pedido.UsuarioId = usuarioId.Value;
            pedido.Status = "Pendente";
        }

        if (ModelState.IsValid)
        {
            _context.Add(pedido);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        ViewBag.Usuarios = new SelectList(_context.Usuarios, "Id", "Nome", pedido.UsuarioId);
        return View(pedido);
    }

    // GET: Pedidos/Edit/5 (somente administrador)
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        var pedido = await _context.Pedidos
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        // Bloqueia edição após confirmação
        if (pedido.Status != "Pendente")
        {
            TempData["Erro"] = "Somente pedidos pendentes podem ser editados.";
            return RedirectToAction(nameof(Index));
        }

        return View(pedido);
    }

    // POST: Pedidos/AlterarStatus (somente administrador)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlterarStatus(int id, string status)
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        var mensagens = new Dictionary<string, string>
        {
            ["Confirmado"] = "Seu pedido #{0} foi confirmado ✅",
            ["Em preparo"] = "Seu pedido #{0} está em preparo 👨‍🍳",
            ["Saiu para entrega"] = "Seu pedido #{0} saiu para entrega 🚚",
            ["Entregue"] = "Seu pedido #{0} foi entregue. Bom apetite! 🍔"
        };

        if (!mensagens.ContainsKey(status))
            return RedirectToAction(nameof(Details), new { id });

        var pedido = await _context.Pedidos
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        if (pedido.Status == "Cancelado" || pedido.Status == status)
            return RedirectToAction(nameof(Details), new { id });

        pedido.Status = status;
        await _context.SaveChangesAsync();

        // o aviso só sai depois de o status estar salvo
        await _push.EnviarAsync(
            pedido.Usuario?.PushToken,
            "Pedido atualizado",
            string.Format(mensagens[status], pedido.Id));

        TempData["Sucesso"] = $"Status alterado para {status}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: Pedidos/Edit/5 (somente administrador)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pedido pedido)
    {
        if (id != pedido.Id)
            return NotFound();

        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        var pedidoDb = await _context.Pedidos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedidoDb == null)
            return NotFound();

        if (pedidoDb.Status != "Pendente")
        {
            TempData["Erro"] = "Somente pedidos pendentes podem ser editados.";
            return RedirectToAction(nameof(Index));
        }

        // Atualiza apenas os campos permitidos
        pedidoDb.Status = pedido.Status;
        pedidoDb.ValorTotal = pedido.ValorTotal;

        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Pedido atualizado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    // GET: Pedidos/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var pedido = await _context.Pedidos
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        if (!UsuarioPodeAcessarPedido(pedido))
            return RedirectToAction(nameof(Index));

        return View(pedido);
    }

    // POST: Pedidos/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pedido = await _context.Pedidos.FindAsync(id);

        if (pedido == null)
            return NotFound();

        if (!UsuarioPodeAcessarPedido(pedido))
            return RedirectToAction(nameof(Index));

        _context.Pedidos.Remove(pedido);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // POST: Pedidos/FinalizarPagamento/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizarPagamento(int id)
    {
        var pedido = await _context.Pedidos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        if (!UsuarioPodeAcessarPedido(pedido))
            return RedirectToAction(nameof(Index));

        if (pedido.Status != "Pendente")
        {
            TempData["Erro"] = "Este pedido não está pendente de pagamento.";
            return RedirectToAction(nameof(Index));
        }

        pedido.Status = "Confirmado";
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Pagamento realizado com sucesso!";
        return RedirectToAction(nameof(Index));
    }

    // POST: Pedidos/Cancelar/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id)
    {
        var pedido = await _context.Pedidos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        if (!UsuarioPodeAcessarPedido(pedido))
            return RedirectToAction(nameof(Index));

        if (pedido.Status != "Pendente")
        {
            TempData["Erro"] = "Este pedido não pode mais ser cancelado.";
            return RedirectToAction(nameof(Index));
        }

        pedido.Status = "Cancelado";
        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Pedido cancelado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    // GET: Pedidos/Pagamento/5
    public async Task<IActionResult> Pagamento(int id)
    {
        var pedido = await _context.Pedidos
            .Include(p => p.Usuario)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
            return NotFound();

        if (!UsuarioPodeAcessarPedido(pedido))
            return RedirectToAction(nameof(Index));

        return View(pedido);
    }

    // Apaga o histórico de pedidos do usuário logado
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApagarHistorico()
    {
        var usuarioId = HttpContext.Session.GetInt32("UsuarioId");

        if (!usuarioId.HasValue)
            return RedirectToAction("Index", "Login");

        var pedidos = await _context.Pedidos
            .Where(p => p.UsuarioId == usuarioId.Value)
            .ToListAsync();

        if (pedidos.Any())
        {
            var pedidoIds = pedidos.Select(p => p.Id).ToList();

            var itens = await _context.ItensPedidos
                .Where(i => pedidoIds.Contains(i.PedidoId))
                .ToListAsync();

            _context.ItensPedidos.RemoveRange(itens);
            _context.Pedidos.RemoveRange(pedidos);

            await _context.SaveChangesAsync();
        }

        TempData["Sucesso"] = "Seu histórico de pedidos foi apagado.";
        return RedirectToAction(nameof(Index));
    }

    // Métodos auxiliares
    private bool EhAdministrador()
    {
        return HttpContext.Session.GetString("Perfil") == "Administrador";
    }

    private bool UsuarioPodeAcessarPedido(Pedido pedido)
    {
        if (EhAdministrador())
            return true;

        var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
        return usuarioId.HasValue && pedido.UsuarioId == usuarioId.Value;
    }
}