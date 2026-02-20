using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MiddlewareDotnet.Services
{
    // serve para salvar os dados no banco
    public class SupabaseService
    {
        private readonly HttpClient _client;
        private readonly ILogger<SupabaseService> _logger;

        public SupabaseService(IConfiguration config, ILogger<SupabaseService> logger)
        {
            _logger = logger;

            var url = config["Supabase:Url"] ?? throw new Exception("Supabase:Url não configurado");
            var key = config["Supabase:Key"] ?? throw new Exception("Supabase:Key não configurado");

            _client = new HttpClient { BaseAddress = new Uri(url) };
            _client.DefaultRequestHeaders.Add("apikey", key);
            _client.DefaultRequestHeaders.Add("Authorization", $"Bearer {key}");
            // faz o Supabase retornar o registro salvo
            _client.DefaultRequestHeaders.Add("Prefer", "return=representation");
        }

        public async Task<string> SaveAsync(Dictionary<string, JsonElement> pythonData)
        {
            // monta o objeto a salvar, pega os campos do pythonData
            var record = new
            {
                original        = pythonData["original"].GetString(),
                processed_hash  = pythonData["processed_hash"].GetString(),
                delay_seconds   = pythonData["delay_seconds"].GetDouble(),
                integrity_hash  = pythonData["integrity_hash"].GetString()
            };

            _logger.LogInformation("Salvando no Supabase...");

            var response = await _client.PostAsJsonAsync("/rest/v1/processed_jobs", record);

            if (!response.IsSuccessStatusCode)
            {
                var erro = await response.Content.ReadAsStringAsync();
                _logger.LogError("Erro ao salvar no Supabase: {Erro}", erro);
                throw new Exception($"Supabase retornou {(int)response.StatusCode}: {erro}");
            }

            var saved = await response.Content.ReadAsStringAsync();
            _logger.LogInformation("Salvo com sucesso no Supabase");
            return saved;
        }
    }
}