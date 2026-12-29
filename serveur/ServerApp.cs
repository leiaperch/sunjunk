using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Coop.Server
{
    public static class ServerApp
    {
        private const int Ipv6Prefix = 8, SpareConnections = 32;

        public static WebApplication Build(Options options)
        {
            var builder = WebApplication.CreateBuilder();
            // Les journaux de l'hôte peuvent contenir des adresses.
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://" + options.Host + ":" + options.Port);
            builder.WebHost.ConfigureKestrel(k => k.Limits.MaxConcurrentConnections = options.MaxConnections + SpareConnections);
            WebApplication app = builder.Build();
            var lobby = new Lobby(options);
            app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(15) });
            app.MapGet("/sante", () => Results.Text("ok " + lobby.RoomCount));
            app.Map("/ws", context => Serve(context, lobby));
            return app;
        }

        private static async System.Threading.Tasks.Task Serve(HttpContext context, Lobby lobby)
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            string address = AddressOf(context, lobby.Options);
            if (!lobby.Admit(address))
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }
            try
            {
                using var socket = await context.WebSockets.AcceptWebSocketAsync();
                await new Connection(socket, lobby).Run();
            }
            finally
            {
                lobby.Release(address);
            }
        }

        private static string AddressOf(HttpContext context, Options options)
        {
            if (options.BehindProxy)
            {
                string forwarded = context.Request.Headers["X-Forwarded-For"].ToString().Split(',').Last().Trim();
                if (IPAddress.TryParse(forwarded, out IPAddress real)) return Group(real);
            }
            return Group(context.Connection.RemoteIpAddress);
        }

        /// <summary>Adresse à compter : l'IPv4, ou le préfixe /64 qu'un abonné reçoit en IPv6.</summary>
        public static string Group(IPAddress address)
        {
            if (address == null) return "";
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            return address.AddressFamily == AddressFamily.InterNetworkV6
                ? Convert.ToHexString(address.GetAddressBytes(), 0, Ipv6Prefix)
                : address.ToString();
        }
    }
}
