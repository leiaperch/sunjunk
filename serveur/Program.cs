using Coop.Server;
using Microsoft.AspNetCore.Builder;

var options = Options.FromEnvironment();
WebApplication app = ServerApp.Build(options);
Log.Write("serveur à l'écoute sur le port " + options.Port);
app.Run();
