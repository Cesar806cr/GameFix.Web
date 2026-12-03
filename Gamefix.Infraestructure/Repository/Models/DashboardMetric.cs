namespace Gamefix.Infraestructure.Repository.Models;

public sealed record ProductoMasVendidoResultado(string Nombre, decimal UnidadesVendidas);

public sealed record ReservaPorEstadoResultado(string NombreEstado, string Color, int Cantidad);
