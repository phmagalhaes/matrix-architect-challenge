namespace MiddlewareDotnet.Services
{
    // serve para tentar executar uma ação várias vezes antes de considerar que falhou de vez
    public class RetryPolicy
    {
        // num de tentativas e delay inicial que vai aumentando
        private readonly int _maxAttempts = 3;
        private readonly int _baseDelaySeconds = 1;

        // executa a request com o retry
        public async Task<HttpResponseMessage> ExecuteAsync(
            Func<Task<HttpResponseMessage>> action,
            CircuitBreaker circuitBreaker,
            ILogger logger)
        {
            for (int attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                // antes de tentar ve se ta certo o circuit braker
                if (!circuitBreaker.AllowRequest())
                {
                    logger.LogWarning("Circuit Breaker OPEN — tentativa {Attempt} bloqueada", attempt);
                    throw new CircuitOpenException();
                }

                // faz de verdade o retry policy
                try
                {
                    logger.LogInformation("Tentativa {Attempt}/{Max}", attempt, _maxAttempts);
                    var response = await action();

                    if (response.IsSuccessStatusCode)
                    {
                        circuitBreaker.RecordSuccess();
                        logger.LogInformation("Tentativa {Attempt} bem-sucedida", attempt);
                        return response;
                    }

                    logger.LogWarning(
                        "Tentativa {Attempt}/{Max} retornou {Status}",
                        attempt, _maxAttempts, (int)response.StatusCode);

                    if (attempt == _maxAttempts)
                    {
                        circuitBreaker.RecordFailure();
                        return response;
                    }
                }
                catch (Exception ex) when (ex is not CircuitOpenException)
                {
                    logger.LogWarning(ex, "Tentativa {Attempt}/{Max} lançou exceção", attempt, _maxAttempts);

                    if (attempt == _maxAttempts)
                    {
                        circuitBreaker.RecordFailure();
                        throw;
                    }
                }

                // aumenta os tempos em cada req
                var delay = TimeSpan.FromSeconds(_baseDelaySeconds * Math.Pow(2, attempt - 1));
                logger.LogInformation("Aguardando {Delay}s antes da próxima tentativa...", delay.TotalSeconds);
                await Task.Delay(delay);
            }

            throw new InvalidOperationException("Retry loop terminou inesperadamente");
        }
    }

    public class CircuitOpenException : Exception
    {
        public CircuitOpenException() : base("Circuit Breaker está OPEN") { }
    }
}