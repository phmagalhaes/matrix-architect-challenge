using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;
using MiddlewareDotnet.Services;

namespace MiddlewareDotnet.Controllers
{
    [ApiController] //controller da api
    [Route("[controller]")] // route é /execute
    public class ExecuteController : ControllerBase
    {
        // dependencias
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly PythonLoadBalancer _loadBalancer;
        private readonly CircuitBreaker _circuitBreaker;
        private readonly RetryPolicy _retryPolicy;
        private readonly SupabaseService _supabase;
        private readonly ILogger<ExecuteController> _logger;

        // importa os services do pogram.cs
        public ExecuteController(
            IHttpClientFactory httpClientFactory,
            PythonLoadBalancer loadBalancer,
            CircuitBreaker circuitBreaker,
            RetryPolicy retryPolicy,
            SupabaseService supabase,
            ILogger<ExecuteController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _loadBalancer = loadBalancer;
            _circuitBreaker = circuitBreaker;
            _retryPolicy = retryPolicy;
            _supabase = supabase;
            _logger = logger;
        }

        [HttpGet] // endpoint get
        public async Task<IActionResult> Get()
        {
            var client = _httpClientFactory.CreateClient();
            var instanceUrl = _loadBalancer.GetNextInstance();

            var payload = new { input_data = "Matrix Architect Challenge" };
            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            try
            {
                var response = await _retryPolicy.ExecuteAsync(
                    () => client.PostAsync($"{instanceUrl}/process", content),
                    _circuitBreaker,
                    _logger);

                var responseString = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, new
                    {
                        instancia_usada = instanceUrl,
                        mensagem = "Todas as tentativas falharam",
                        circuit = _circuitBreaker.GetStatus(),
                        detalhe = responseString
                    });
                }

                var pythonData = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(responseString);

                if (pythonData == null)
                    return StatusCode(502, new { mensagem = "Resposta vazia do Python" });

                if (!pythonData.TryGetValue("integrity_hash", out var hashElement))
                    return StatusCode(422, new { mensagem = "Campo integrity_hash ausente" });

                var receivedHash = hashElement.GetString() ?? "";

                if (!IntegrityValidator.Validate(pythonData, receivedHash))
                {
                    _logger.LogError("Falha de integridade! Hash recebido: {Hash}", receivedHash);
                    return StatusCode(422, new
                    {
                        mensagem = "Falha de integridade — hash não confere, dado rejeitado",
                        circuit = _circuitBreaker.GetStatus()
                    });
                }

                // salva no supabase
                string savedRecord;
                try
                {
                    savedRecord = await _supabase.SaveAsync(pythonData);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Falha ao persistir no Supabase");
                    return StatusCode(500, new
                    {
                        mensagem = "Dado válido mas falha ao salvar no Supabase",
                        erro = ex.Message,
                        circuit = _circuitBreaker.GetStatus()
                    });
                }

                return Ok(new
                {
                    instancia_usada = instanceUrl,
                    status = "Sucesso — integridade OK, salvo no Supabase",
                    circuit = _circuitBreaker.GetStatus(),
                    python_data = pythonData,
                    supabase_record = JsonSerializer.Deserialize<dynamic>(savedRecord)
                });
            }
            catch (CircuitOpenException)
            {
                return StatusCode(503, new
                {
                    mensagem = "Circuit Breaker OPEN — serviço bloqueado temporariamente",
                    circuit = _circuitBreaker.GetStatus()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(502, new
                {
                    instancia_usada = instanceUrl,
                    mensagem = $"Erro de conexão após todas as tentativas: {ex.Message}",
                    circuit = _circuitBreaker.GetStatus()
                });
            }
        }

        [HttpGet("status")]
        public IActionResult Status()
        {
            return Ok(_circuitBreaker.GetStatus());
        }
    }
}