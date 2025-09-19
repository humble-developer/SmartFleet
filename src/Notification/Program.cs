//using Serilog;

//var builder = WebApplication.CreateBuilder(args);
//builder.Host.UseSerilog((ctx, lc) => lc.WriteTo.Console());
//var app = builder.Build();

//app.MapPost("/notify/email", (NotificationRequest n) =>
//{
//    // Hook into real email/SMS provider in production
//    Console.WriteLine($"Notify EMAIL to {n.To}: {n.Subject} / {n.Body}");
//    return Results.Ok();
//});

//app.MapPost("/notify/sms", (NotificationRequest n) =>
//{
//    Console.WriteLine($"Notify SMS to {n.To}: {n.Body}");
//    return Results.Ok();
//});

//app.Run();

//public record NotificationRequest(string To, string Subject, string Body);
using Serilog;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog (console + from config if needed)
builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("ServiceName", "SmartFleet.NotificationService")
    .WriteTo.Console()
);

var app = builder.Build();

// Middleware: Correlation ID
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
                        ?? Guid.NewGuid().ToString();

    context.Response.Headers["X-Correlation-ID"] = correlationId;

    using (LogContext.PushProperty("CorrelationId", correlationId))
    {
        context.TraceIdentifier = correlationId;
        await next();
    }
});

// Endpoints
app.MapPost("/notify/email", (NotificationRequest n) =>
{
    Log.Information("Notify EMAIL to {To} | Subject: {Subject} | Body: {Body}",
        n.To, n.Subject, n.Body);

    return Results.Ok(new { Status = "Email sent", To = n.To });
});

app.MapPost("/notify/sms", (NotificationRequest n) =>
{
    Log.Information("Notify SMS to {To} | Body: {Body}", n.To, n.Body);

    return Results.Ok(new { Status = "SMS sent", To = n.To });
});

app.Run();

public record NotificationRequest(string To, string Subject, string Body);
