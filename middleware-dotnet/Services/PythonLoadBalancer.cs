namespace MiddlewareDotnet.Services
{
    // serve para alterar a requisição entre as duas intancias python
    public class PythonLoadBalancer
    {
        // lista das instancias
        private readonly string[] _instances = new[]
        {
            "http://python-service-1:8000",
            "http://python-service-2:8000"
        };

        private int _counter = 0;

        // altera de uma em uma
        public string GetNextInstance()
        {
            var index = Interlocked.Increment(ref _counter) % _instances.Length;
            return _instances[index];
        }
    }
}