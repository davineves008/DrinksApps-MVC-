using Microsoft.AspNetCore.Http;
using System.IO;
using DrinksApps.Data;
using DrinksApps.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

public class ProdutosController : Controller
{
    private readonly AppDbContext _context;

    public ProdutosController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Produtos?busca=coca
    public async Task<IActionResult> Index(string? busca)
    {
        return View(await BuscarProdutos(busca));
    }

    // GET: Produtos/Lanches?busca=cheddar
    public async Task<IActionResult> Lanches(string? busca)
    {
        return View(await BuscarProdutos(busca, 1));
    }

    // GET: Produtos/Bebidas?busca=coca
    public async Task<IActionResult> Bebidas(string? busca)
    {
        return View(await BuscarProdutos(busca, 2));
    }

    // Busca usada pelas três páginas
    private async Task<List<Produto>> BuscarProdutos(string? busca, int? categoriaId = null)
    {
        var produtos = _context.Produtos
            .Include(p => p.Categoria)
            .AsQueryable();

        if (categoriaId.HasValue)
            produtos = produtos.Where(p => p.CategoriaId == categoriaId.Value);

        busca = busca?.Trim();

        if (!string.IsNullOrEmpty(busca))
            produtos = produtos.Where(p => p.Nome.Contains(busca));

        ViewData["Busca"] = busca;

        return await produtos.OrderBy(p => p.Nome).ToListAsync();
    }

    // GET: Produtos/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var produto = await _context.Produtos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (produto == null)
            return NotFound();

        return View(produto);
    }

    // GET: Produtos/Create
    public IActionResult Create()
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        ViewBag.Categorias = new SelectList(_context.Categorias, "Id", "Nome");
        return View();
    }

    // POST: Produtos/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Produto produto, IFormFile? imagem, string Preco)
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        // Converte o preço digitado com vírgula ou ponto
        if (!string.IsNullOrEmpty(Preco))
        {
            produto.Preco = decimal.Parse(
                Preco.Replace(",", "."),
                System.Globalization.CultureInfo.InvariantCulture);
        }

        if (produto.Estoque <= 0)
        {
            ModelState.AddModelError("Estoque", "O estoque deve ser maior que zero.");
            ViewBag.Categorias = new SelectList(_context.Categorias, "Id", "Nome", produto.CategoriaId);
            return View(produto);
        }

        if (imagem != null && imagem.Length > 0)
            produto.ImagemUrl = await SalvarImagem(imagem);

        _context.Produtos.Add(produto);
        await _context.SaveChangesAsync();

        return RedirecionarPorCategoria(produto.CategoriaId);
    }

    // GET: Produtos/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        if (id == null)
            return NotFound();

        var produto = await _context.Produtos.FindAsync(id);

        if (produto == null)
            return NotFound();

        ViewBag.Categorias = new SelectList(_context.Categorias, "Id", "Nome", produto.CategoriaId);
        return View(produto);
    }

    // POST: Produtos/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Produto produto, IFormFile? imagem)
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        if (id != produto.Id)
            return NotFound();

        var produtoBanco = await _context.Produtos.FindAsync(id);

        if (produtoBanco == null)
            return NotFound();

        if (produto.Estoque <= 0)
        {
            ModelState.AddModelError("Estoque", "O estoque deve ser maior que zero.");
            ViewBag.Categorias = new SelectList(_context.Categorias, "Id", "Nome", produto.CategoriaId);
            return View(produto);
        }

        produtoBanco.Nome = produto.Nome;
        produtoBanco.Descricao = produto.Descricao;
        produtoBanco.Preco = produto.Preco;
        produtoBanco.Estoque = produto.Estoque;
        produtoBanco.Ativo = produto.Ativo;
        produtoBanco.CategoriaId = produto.CategoriaId;

        if (imagem != null && imagem.Length > 0)
        {
            if (!string.IsNullOrEmpty(produtoBanco.ImagemUrl))
            {
                var imagemAntiga = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    produtoBanco.ImagemUrl.TrimStart('/'));

                if (System.IO.File.Exists(imagemAntiga))
                    System.IO.File.Delete(imagemAntiga);
            }

            produtoBanco.ImagemUrl = await SalvarImagem(imagem);
        }

        await _context.SaveChangesAsync();

        return RedirecionarPorCategoria(produtoBanco.CategoriaId);
    }

    // GET: Produtos/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        if (id == null)
            return NotFound();

        var produto = await _context.Produtos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (produto == null)
            return NotFound();

        return View(produto);
    }

    // POST: Produtos/DeleteConfirmed/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!EhAdministrador())
            return RedirectToAction(nameof(Index));

        var produto = await _context.Produtos.FindAsync(id);

        if (produto != null)
        {
            _context.Produtos.Remove(produto);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    // Métodos auxiliares
    private bool EhAdministrador()
    {
        return HttpContext.Session.GetString("Perfil") == "Administrador";
    }

    private async Task<string> SalvarImagem(IFormFile imagem)
    {
        var pasta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/produtos");
        Directory.CreateDirectory(pasta);

        var nomeArquivo = Guid.NewGuid() + Path.GetExtension(imagem.FileName);

        using (var stream = new FileStream(Path.Combine(pasta, nomeArquivo), FileMode.Create))
        {
            await imagem.CopyToAsync(stream);
        }

        return "/images/produtos/" + nomeArquivo;
    }

    private IActionResult RedirecionarPorCategoria(int? categoriaId)
    {
        if (categoriaId == 1)
            return RedirectToAction(nameof(Lanches));

        if (categoriaId == 2)
            return RedirectToAction(nameof(Bebidas));

        return RedirectToAction(nameof(Index));
    }
}