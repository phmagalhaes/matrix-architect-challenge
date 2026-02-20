namespace MiddlewareDotnet.Services
{
    public enum CircuitState
    {
        Closed,   // sistema funcinando normal
        Open,     // sistema para de funcionar
        HalfOpen  // teste, se passar closed, se der ruim open
    }

    // estado compartilhado entre todas as requisições
    public class CircuitBreaker
    {
        private CircuitState _state = CircuitState.Closed;
        private int _failureCount = 0;
        private DateTime _openedAt = DateTime.MinValue;

        // numero de falhas para bloquear
        private readonly int _failureThreshold = 3;
        // tempo que fica bloqueado
        private readonly TimeSpan _openDuration = TimeSpan.FromSeconds(15);

        // lock serve para que duas requisições simultâneas não corrompam o estado ao mesmo tempo
        private readonly object _lock = new();

        public CircuitState State
        {
            get
            {
                lock (_lock)
                {
                    // verifica se já passou o tempo de bloqueio se sim, transiciona automaticamente para HalfOpen
                    if (_state == CircuitState.Open &&
                        DateTime.UtcNow - _openedAt >= _openDuration)
                    {
                        _state = CircuitState.HalfOpen;
                    }
                    return _state;
                }
            }
        }

        // cchamado antes de cada tentativa
        public bool AllowRequest()
        {
            var state = State;
            return state == CircuitState.Closed || state == CircuitState.HalfOpen;
        }

        // chamado pra quando o py responder com sucesso
        public void RecordSuccess()
        {
            lock (_lock)
            {
                _failureCount = 0;
                _state = CircuitState.Closed;
            }
        }

        // chamado pra quando o py falhar
        public void RecordFailure()
        {
            lock (_lock)
            {
                _failureCount++;

                // ee estava testando e falhou de novo, volta para Open
                // ou se atingiu o limite de falha abre o circuito
                if (_state == CircuitState.HalfOpen || _failureCount >= _failureThreshold)
                {
                    _state = CircuitState.Open;
                    _openedAt = DateTime.UtcNow;
                }
            }
        }

        // para o front
        public object GetStatus()
        {
            lock (_lock)
            {
                DateTime? openedAtNullable = _openedAt == DateTime.MinValue ? null : _openedAt;
                DateTime? willRetryAt = _state == CircuitState.Open ? _openedAt + _openDuration : null;

                return new
                {
                    state = _state.ToString(),
                    failureCount = _failureCount,
                    openedAt = openedAtNullable,
                    willRetryAt = willRetryAt
                };
            }
        }
    }
}