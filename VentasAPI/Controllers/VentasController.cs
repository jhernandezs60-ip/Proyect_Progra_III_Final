using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VentasAPI.Data;
using VentasAPI.Models;

namespace VentasAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class VentasController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VentasController(ApplicationDbContext context)
        {
            _context = context;
        }

        public class RegistrarVentaRequest
        {
            public int IdVendedor { get; set; }
            public decimal MontoVenta { get; set; }
        }

        [HttpGet("resumen")]
        public async Task<IActionResult> ObtenerResumen()
        {
            var ventas = await _context.Ventas
                .OrderByDescending(v => v.Fecha)
                .Select(v => new
                {
                    v.IdVenta,
                    v.IdVendedor,
                    v.NombreVendedor,
                    v.MontoVenta,
                    v.PorcentajeComision,
                    v.Comision,
                    v.Fecha
                })
                .ToListAsync();

            return Ok(ventas);
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerVentas()
        {
            var ventas = await _context.Ventas
                .OrderByDescending(v => v.Fecha)
                .Select(v => new
                {
                    v.IdVenta,
                    v.IdVendedor,
                    v.NombreVendedor,
                    v.MontoVenta,
                    v.PorcentajeComision,
                    v.Comision,
                    v.Fecha
                })
                .ToListAsync();

            return Ok(ventas);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> ObtenerVentaPorId(int id)
        {
            var venta = await _context.Ventas
                .Where(v => v.IdVenta == id)
                .Select(v => new
                {
                    v.IdVenta,
                    v.IdVendedor,
                    v.NombreVendedor,
                    v.MontoVenta,
                    v.PorcentajeComision,
                    v.Comision,
                    v.Fecha
                })
                .FirstOrDefaultAsync();

            if (venta == null)
            {
                return NotFound("Venta no encontrada.");
            }

            return Ok(venta);
        }

        [HttpGet("vendedor/{idVendedor}")]
        public async Task<IActionResult> ObtenerVentasPorVendedor(int idVendedor)
        {
            var ventas = await _context.Ventas
                .Where(v => v.IdVendedor == idVendedor)
                .OrderByDescending(v => v.Fecha)
                .Select(v => new
                {
                    v.IdVenta,
                    v.IdVendedor,
                    v.NombreVendedor,
                    v.MontoVenta,
                    v.PorcentajeComision,
                    v.Comision,
                    v.Fecha
                })
                .ToListAsync();

            return Ok(ventas);
        }

        [HttpPost]
        public async Task<IActionResult> RegistrarVenta([FromBody] RegistrarVentaRequest request)
        {
            return await GuardarVenta(request);
        }

        [HttpPost("registrar")]
        public async Task<IActionResult> RegistrarVentaConRuta([FromBody] RegistrarVentaRequest request)
        {
            return await GuardarVenta(request);
        }

        private async Task<IActionResult> GuardarVenta(RegistrarVentaRequest request)
        {
            if (request == null)
            {
                return BadRequest("La solicitud está vacía.");
            }

            if (request.IdVendedor <= 0)
            {
                return BadRequest("El vendedor no es válido.");
            }

            if (request.MontoVenta <= 0)
            {
                return BadRequest("El monto de venta debe ser mayor a cero.");
            }

            var vendedor = await _context.Vendedores
                .FirstOrDefaultAsync(v => v.IdVendedor == request.IdVendedor);

            if (vendedor == null)
            {
                return NotFound("No se encontró el vendedor.");
            }

            decimal porcentajeComision = CalcularPorcentajeComision(request.MontoVenta);
            decimal comision = request.MontoVenta * porcentajeComision;

            var venta = new Venta
            {
                IdVendedor = vendedor.IdVendedor,
                NombreVendedor = vendedor.Nombre,
                MontoVenta = request.MontoVenta,
                PorcentajeComision = porcentajeComision,
                Comision = comision,
                Fecha = DateTime.Now
            };

            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Venta registrada correctamente.",
                venta.IdVenta,
                venta.IdVendedor,
                venta.NombreVendedor,
                venta.MontoVenta,
                venta.PorcentajeComision,
                venta.Comision,
                venta.Fecha
            });
        }

        private decimal CalcularPorcentajeComision(decimal montoVenta)
        {
            if (montoVenta >= 6000)
            {
                return 0.10m;
            }

            if (montoVenta >= 3000)
            {
                return 0.07m;
            }

            return 0.05m;
        }

        [HttpGet("mejor-vendedor")]
        public async Task<IActionResult> ObtenerMejorVendedor()
        {
            var mejorVendedor = await _context.Ventas
                .GroupBy(v => new { v.IdVendedor, v.NombreVendedor })
                .Select(g => new
                {
                    g.Key.IdVendedor,
                    g.Key.NombreVendedor,
                    TotalVentas = g.Sum(v => v.MontoVenta),
                    TotalComision = g.Sum(v => v.Comision)
                })
                .OrderByDescending(x => x.TotalVentas)
                .FirstOrDefaultAsync();

            if (mejorVendedor == null)
            {
                return NotFound("No hay ventas registradas.");
            }

            return Ok(mejorVendedor);
        }

        [HttpGet("resumen-general")]
        public async Task<IActionResult> ObtenerResumenGeneral()
        {
            var totalVentasRegistradas = await _context.Ventas.CountAsync();
            var totalVendido = await _context.Ventas.SumAsync(v => v.MontoVenta);
            var totalComision = await _context.Ventas.SumAsync(v => v.Comision);

            var mejorVendedor = await _context.Ventas
                .GroupBy(v => new { v.IdVendedor, v.NombreVendedor })
                .Select(g => new
                {
                    g.Key.IdVendedor,
                    g.Key.NombreVendedor,
                    TotalVentas = g.Sum(v => v.MontoVenta),
                    TotalComision = g.Sum(v => v.Comision)
                })
                .OrderByDescending(x => x.TotalVentas)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                TotalVentasRegistradas = totalVentasRegistradas,
                TotalVendido = totalVendido,
                TotalComision = totalComision,
                MejorVendedor = mejorVendedor
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarVenta(int id)
        {
            var venta = await _context.Ventas.FirstOrDefaultAsync(v => v.IdVenta == id);

            if (venta == null)
            {
                return NotFound("Venta no encontrada.");
            }

            _context.Ventas.Remove(venta);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Venta eliminada correctamente.",
                idVenta = id
            });
        }
    }
}