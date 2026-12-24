using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace LogBook.Socket
{
    public static class LogbookSocketServer
    {
        /// <summary>
        /// Registers the WebSocket middleware and maps the logbook WebSocket endpoint.
        /// Call app.UseWebSockets() before this if you need custom keep-alive settings.
        /// </summary>
        public static WebApplication MapLogbookWebSockets(this WebApplication app, string path = "/ws/logbog")
        {
            app.UseWebSockets();

            app.Map(path, async context =>
            {
                if (!context.WebSockets.IsWebSocketRequest)
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    return;
                }

                var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                var handler = context.RequestServices.GetRequiredService<LogbookWebSockets>();
                await handler.HandleAsync(webSocket, context.RequestAborted);
            });

            return app;
        }
    }
}
