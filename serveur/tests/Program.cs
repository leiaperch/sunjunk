using System;
using Coop.Tests;

// Sans argument : tout. Sinon « codec », « reseau », « modes », « salles », « bricolages » ou « equilibre » ; « codec » accepte une arène, « equilibre » accepte « monstres » ou deux numéros de niveaux.
string only = args.Length > 0 ? args[0] : "";
if (only == "" || only == "codec") CodecTests.Run(args.Length > 1 ? args[1] : "");
if (only == "" || only == "reseau") NetTests.Run();
if (only == "" || only == "modes") NetTests.EachMode();
if (only == "" || only == "salles") NetTests.Rooms();
if (only == "" || only == "bricolages") TinkerTests.Run();
if (only == "" || only == "tuto") LessonTests.Run();
if (only == "" || only == "equilibre") BalanceTests.Run(args);
Console.WriteLine($"{Check.Passed} vérifications réussies, {Check.Failed} en échec");
return Check.Failed == 0 ? 0 : 1;
