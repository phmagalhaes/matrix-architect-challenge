var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient();

// cors necessário para fazer o front conseguir chamar o middleware .net
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// "importação" dos servicos pra não precisar criar obj manualmente toda vez
builder.Services.AddSingleton<MiddlewareDotnet.Services.PythonLoadBalancer>();
builder.Services.AddSingleton<MiddlewareDotnet.Services.CircuitBreaker>();
builder.Services.AddSingleton<MiddlewareDotnet.Services.RetryPolicy>();
builder.Services.AddSingleton<MiddlewareDotnet.Services.SupabaseService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// necessários para o projeto rodar
app.UseRouting();
app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();