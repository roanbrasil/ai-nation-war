// Servidor dedicado do AI Nation WAR: ainw-servidor [porta]
int porta = args.Length > 0 ? int.Parse(args[0]) : Cinzas.Core.Servidor.Porta;
using var s = new Cinzas.Core.Servidor(porta, m => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {m}"));
Console.WriteLine($"AI Nation WAR, servidor na porta {s.PortaReal}. Ctrl+C encerra."); await Task.Delay(-1);
