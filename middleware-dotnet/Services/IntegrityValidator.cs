using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MiddlewareDotnet.Services
{
    // serve para conferir se os hashs batem, se batem salva no banco se nao da erro
    public static class IntegrityValidator
    {
        public static bool Validate(Dictionary<string, JsonElement> payload, string receivedHash)
        {
            // todo o processo de fazer o hash igual é feito no python para validar
            // aqui deu erro em alguns momentos, porque eles tinham padrões diferentes, por exemplo,
            // o do py vinha com espaço, e o do node nao, entao todo esse código é pra fazer os hashs ficarem iguais
            var node = new JsonObject();

            foreach (var kv in payload
                .Where(k => k.Key != "integrity_hash")
                .OrderBy(k => k.Key))
            {
                node[kv.Key] = JsonNode.Parse(kv.Value.GetRawText());
            }

            var canonical = node.ToJsonString(new JsonSerializerOptions
            {
                WriteIndented = false
            });

            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
            var computedHash = Convert.ToHexString(bytes).ToLower();

            return computedHash == receivedHash.ToLower();
        }
    }
}