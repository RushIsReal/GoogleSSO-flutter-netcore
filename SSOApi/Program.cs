
namespace SSOApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddAuthorization();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddHttpClient();
            var app = builder.Build();

            // Middleware para validar Google ID Token
            app.Use(async (context, next) =>
            {
                try
                {


                    var authHeader = context.Request.Headers["Authorization"].ToString();

                    if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer "))
                    {
                        context.Response.StatusCode = 401;
                        await context.Response.WriteAsync("Missing or invalid Authorization header");
                        return;
                    }

                    var token = authHeader["Bearer ".Length..].Trim();

                    var httpClient = context.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient();
                    var response = await httpClient.GetAsync($"https://oauth2.googleapis.com/tokeninfo?id_token={token}");

                    if (!response.IsSuccessStatusCode)
                    {
                        context.Response.StatusCode = 401;
                        await context.Response.WriteAsync("Invalid Google token");
                        return;
                    }

                    var payload = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();

                    // Podés guardar los claims en el contexto para usarlos en tus endpoints
                    context.Items["GoogleClaims"] = payload;

                    //Guarda en base el usuario 
                }
                catch (Exception ex)
                {

                    throw;
                }
                await next();
            });

            // Endpoint protegido
            app.MapGet("/protected", (HttpContext ctx) =>
            {
                var claims = ctx.Items["GoogleClaims"] as Dictionary<string, object>;
                return Results.Ok(new
                {
                    Message = "Token válido",
                    Email = claims?["email"],
                    Name = claims?["name"]
                });
            });


            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();



            app.Run();
        }
    }
}
