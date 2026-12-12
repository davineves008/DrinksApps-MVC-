using System.Net.Http.Json;

namespace DrinksApps.Services
{
    public class PushService
    {
        private readonly HttpClient _http;
        private readonly ILogger<PushService> _log;

        public PushService(HttpClient http, ILogger<PushService> log)
        {
            _http = http;
            _log = log;
        }

        public async Task EnviarAsync(string? token, string titulo, string mensagem)
        {
            if (string.IsNullOrWhiteSpace(token) ||
                !token.StartsWith("ExponentPushToken["))
                return;

            try
            {
                var resposta = await _http.PostAsJsonAsync(
                    "https://exp.host/--/api/v2/push/send",
                    new
                    {
                        to = token,
                        title = titulo,
                        body = mensagem,
                        sound = "default",
                        channelId = "default"
                    });

                if (!resposta.IsSuccessStatusCode)
                    _log.LogWarning("Push falhou: {Status}", resposta.StatusCode);
            }
            catch (Exception ex)
            {
                // falha no aviso nunca pode derrubar o pedido
                _log.LogWarning(ex, "Erro ao enviar push");
            }
        }
    }
}