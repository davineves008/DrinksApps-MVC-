using System.Security.Claims;
using DrinksApps.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/usuarios")]
[Authorize]
public class PushTokenController : ControllerBase
{
    private readonly AppDbContext _context;

    public PushTokenController(AppDbContext context)
    {
        _context = context;
    }

    public record PushTokenDto(string Token);

    [HttpPost("push-token")]
    public async Task<IActionResult> SalvarToken([FromBody] PushTokenDto dto)
    {
        var idTexto = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("sub");

        if (!int.TryParse(idTexto, out var usuarioId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(dto.Token) ||
            !dto.Token.StartsWith("ExponentPushToken["))
            return BadRequest("Token inválido.");

        var usuario = await _context.Usuarios.FindAsync(usuarioId);
        if (usuario == null)
            return NotFound();

        // um aparelho pertence a um usuário só
        var outros = await _context.Usuarios
            .Where(u => u.PushToken == dto.Token && u.Id != usuarioId)
            .ToListAsync();

        foreach (var outro in outros)
            outro.PushToken = null;

        usuario.PushToken = dto.Token;
        await _context.SaveChangesAsync();

        return Ok(new { sucesso = true });
    }
}