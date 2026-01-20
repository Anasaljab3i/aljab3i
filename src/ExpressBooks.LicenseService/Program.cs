using ExpressBooks.LicenseService;
using ExpressBooks.Licensing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<LicenseRepository>();
builder.Services.AddSingleton<LicenseStore>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapPost("/activate", (ActivationRequest request, LicenseStore store) => Results.Ok(store.Activate(request)))
    .WithName("Activate");

app.MapPost("/heartbeat", (HeartbeatRequest request, LicenseStore store) => Results.Ok(store.Heartbeat(request)))
    .WithName("Heartbeat");

app.MapPost("/revoke", (RevokeRequest request, LicenseStore store) => Results.Ok(store.Revoke(request)))
    .WithName("Revoke");

app.MapPost("/transfer-token", (TransferTokenRequest request, LicenseStore store) => Results.Ok(store.CreateTransferToken(request)))
    .WithName("TransferToken");

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }))
    .WithName("Healthz");

app.Run();
