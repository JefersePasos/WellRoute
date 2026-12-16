using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using WellRoute.Models.Dtos;

namespace WellRoute.Web.Services;

// Llamadas a la API para gestionar usuarios y roles. El token va en cada petición.
public sealed class AdminApiClient(HttpClient http)
{
    // ---------- Mi mundo ----------

    public Task<RespuestaApi<ResumenMundoDto>> ObtenerMiMundoAsync(
        string token,
        CancellationToken ct) =>
        EnviarAsync<ResumenMundoDto>(
            HttpMethod.Get,
            "api/mimundo",
            token,
            null,
            ct);

    public Task<RespuestaApi<bool>> GuardarPaisVisitadoAsync(
        string token,
        string codigo,
        bool visitado,
        CancellationToken ct) =>
        EnviarAsync<bool>(
            HttpMethod.Put,
            $"api/mimundo/paises/{Uri.EscapeDataString(codigo)}",
            token,
            new GuardarVisitaRequest
            {
                Visitado = visitado
            },
            ct);
    // ---------- Bucket list ----------

    public Task<RespuestaApi<BucketListDto>> ListarBucketAsync(
        string token, string? categoria, string? estado, CancellationToken ct)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(categoria))
            partes.Add($"categoria={Uri.EscapeDataString(categoria)}");
        if (!string.IsNullOrWhiteSpace(estado))
            partes.Add($"estado={Uri.EscapeDataString(estado)}");

        var ruta = partes.Count == 0 ? "api/bucketlist" : $"api/bucketlist?{string.Join("&", partes)}";
        return EnviarAsync<BucketListDto>(HttpMethod.Get, ruta, token, null, ct);
    }

    public Task<RespuestaApi<List<PaisOpcionDto>>> ListarPaisesBucketAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<PaisOpcionDto>>(HttpMethod.Get, "api/bucketlist/paises", token, null, ct);

    public Task<RespuestaApi<ExperienciaBucketDto>> ObtenerExperienciaAsync(
        string token, int id, CancellationToken ct) =>
        EnviarAsync<ExperienciaBucketDto>(HttpMethod.Get, $"api/bucketlist/{id}", token, null, ct);

    public Task<RespuestaApi<ExperienciaBucketDto>> CrearExperienciaAsync(
        string token, GuardarExperienciaRequest solicitud, CancellationToken ct) =>
        EnviarAsync<ExperienciaBucketDto>(HttpMethod.Post, "api/bucketlist", token, solicitud, ct);

    public Task<RespuestaApi<ExperienciaBucketDto>> ActualizarExperienciaAsync(
        string token, int id, GuardarExperienciaRequest solicitud, CancellationToken ct) =>
        EnviarAsync<ExperienciaBucketDto>(HttpMethod.Put, $"api/bucketlist/{id}", token, solicitud, ct);

    public Task<RespuestaApi<bool>> EliminarExperienciaAsync(string token, int id, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Delete, $"api/bucketlist/{id}", token, null, ct);

    public Task<RespuestaApi<bool>> MarcarExperienciaAsync(
        string token, int id, bool cumplida, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Put, $"api/bucketlist/{id}/cumplida", token,
            new MarcarCumplidaRequest { Cumplida = cumplida }, ct);

    public Task<RespuestaApi<bool>> AgregarExperienciaAlPresupuestoAsync(
        string token, int id, int viajeId, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Post, $"api/bucketlist/{id}/presupuesto", token,
            new AgregarAlPresupuestoRequest { ViajeID = viajeId }, ct);

    // ---------- Usuarios ----------
    public Task<RespuestaApi<List<UsuarioListaDto>>> ListarUsuariosAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<UsuarioListaDto>>(HttpMethod.Get, "api/usuarios", token, null, ct);

    public Task<RespuestaApi<UsuarioDetalleDto>> ObtenerUsuarioAsync(string token, int id, CancellationToken ct) =>
        EnviarAsync<UsuarioDetalleDto>(HttpMethod.Get, $"api/usuarios/{id}", token, null, ct);

    public Task<RespuestaApi<ContrasenaTemporalDto>> CrearUsuarioAsync(
        string token, GuardarUsuarioRequest solicitud, CancellationToken ct) =>
        EnviarAsync<ContrasenaTemporalDto>(HttpMethod.Post, "api/usuarios", token, solicitud, ct);

    public Task<RespuestaApi<UsuarioDetalleDto>> ActualizarUsuarioAsync(
        string token, int id, GuardarUsuarioRequest solicitud, CancellationToken ct) =>
        EnviarAsync<UsuarioDetalleDto>(HttpMethod.Put, $"api/usuarios/{id}", token, solicitud, ct);

    public Task<RespuestaApi<bool>> CambiarEstadoUsuarioAsync(
        string token, int id, bool activo, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Post,
            $"api/usuarios/{id}/{(activo ? "activar" : "desactivar")}", token, null, ct);

    public Task<RespuestaApi<ContrasenaTemporalDto>> RestablecerContrasenaAsync(
        string token, int id, CancellationToken ct) =>
        EnviarAsync<ContrasenaTemporalDto>(HttpMethod.Post,
            $"api/usuarios/{id}/restablecer-contrasena", token, null, ct);

    // ---------- Destinos ----------
    // Los dos primeros son públicos: no llevan token.
    public Task<RespuestaApi<List<DestinoListaDto>>> ListarDestinosPublicosAsync(
        string? buscar, string? categoria, CancellationToken ct)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(buscar))
            partes.Add($"buscar={Uri.EscapeDataString(buscar.Trim())}");
        if (!string.IsNullOrWhiteSpace(categoria))
            partes.Add($"categoria={Uri.EscapeDataString(categoria.Trim())}");

        var ruta = partes.Count == 0 ? "api/destinos" : $"api/destinos?{string.Join("&", partes)}";

        return
            EnviarAsync<List<DestinoListaDto>>(HttpMethod.Get, ruta, null, null, ct);
    }

    public Task<RespuestaApi<DestinoDetalleDto>> ObtenerDestinoPublicoAsync(int id, CancellationToken ct) =>
        EnviarAsync<DestinoDetalleDto>(HttpMethod.Get, $"api/destinos/{id}", null, null, ct);

    public Task<RespuestaApi<PaisInfoDto>> ObtenerPaisDestinoAsync(int id, CancellationToken ct) => 
        EnviarAsync<PaisInfoDto>(HttpMethod.Get,$"api/destinos/{id}/pais", null, null, ct);

    public Task<RespuestaApi<NoticiasDestinoDto>> ObtenerNoticiasDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<NoticiasDestinoDto>(HttpMethod.Get, $"api/destinos/{id}/noticias", null, null, ct);

    public Task<RespuestaApi<List<DestinoListaDto>>> ListarDestinosGestionAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<DestinoListaDto>>(HttpMethod.Get, "api/destinos/gestion", token, null, ct);

    public Task<RespuestaApi<DestinoDetalleDto>> ObtenerDestinoGestionAsync(string token, int id, CancellationToken ct) =>
        EnviarAsync<DestinoDetalleDto>(HttpMethod.Get, $"api/destinos/gestion/{id}", token, null, ct);

    public Task<RespuestaApi<DestinoDetalleDto>> CrearDestinoAsync(
        string token, GuardarDestinoRequest solicitud, CancellationToken ct) =>
        EnviarAsync<DestinoDetalleDto>(HttpMethod.Post, "api/destinos", token, solicitud, ct);

    public Task<RespuestaApi<DestinoDetalleDto>> ActualizarDestinoAsync(
        string token, int id, GuardarDestinoRequest solicitud, CancellationToken ct) =>
        EnviarAsync<DestinoDetalleDto>(HttpMethod.Put, $"api/destinos/{id}", token, solicitud, ct);

    public Task<RespuestaApi<bool>> CambiarEstadoDestinoAsync(
        string token, int id, bool activo, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Post,
            $"api/destinos/{id}/{(activo ? "activar" : "desactivar")}", token, null, ct);

    // ---------- Ficha: datos de APIs externas (públicos) ----------
    public Task<RespuestaApi<ClimaDto>> ObtenerClimaDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<ClimaDto>(HttpMethod.Get, $"api/destinos/{id}/clima", null, null, ct);

    public Task<RespuestaApi<List<LugarDto>>> ObtenerLugaresDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<List<LugarDto>>(HttpMethod.Get, $"api/destinos/{id}/lugares", null, null, ct);

    public Task<RespuestaApi<CuandoIrDto>> ObtenerCuandoIrDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<CuandoIrDto>(HttpMethod.Get, $"api/destinos/{id}/cuando-ir", null, null, ct);

    public Task<RespuestaApi<FeriadosDto>> ObtenerFeriadosDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<FeriadosDto>(HttpMethod.Get, $"api/destinos/{id}/feriados", null, null, ct);

    public Task<RespuestaApi<SismosDto>> ObtenerSismosDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<SismosDto>(HttpMethod.Get, $"api/destinos/{id}/sismos", null, null, ct);

    public Task<RespuestaApi<List<LugarEmblematicoDto>>> ObtenerEmblematicosDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<List<LugarEmblematicoDto>>(HttpMethod.Get, $"api/destinos/{id}/emblematicos", null, null, ct);

    public Task<RespuestaApi<List<FotoDestinoDto>>> ObtenerFotosDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<List<FotoDestinoDto>>(HttpMethod.Get, $"api/destinos/{id}/fotos", null, null, ct);

    public Task<RespuestaApi<List<VideoDestinoDto>>> ObtenerVideosDestinoAsync(int id, CancellationToken ct) =>
        EnviarAsync<List<VideoDestinoDto>>(HttpMethod.Get, $"api/destinos/{id}/videos", null, null, ct);

    // ---------- Favoritos ----------
    public Task<RespuestaApi<List<DestinoListaDto>>> ListarFavoritosAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<DestinoListaDto>>(HttpMethod.Get, "api/favoritos", token, null, ct);

    public Task<RespuestaApi<List<int>>> ListarIdsFavoritosAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<int>>(HttpMethod.Get, "api/favoritos/ids", token, null, ct);

    public Task<RespuestaApi<bool>> AgregarFavoritoAsync(string token, int destinoId, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Post, $"api/favoritos/{destinoId}", token, null, ct);

    public Task<RespuestaApi<bool>> QuitarFavoritoAsync(string token, int destinoId, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Delete, $"api/favoritos/{destinoId}", token, null, ct);

    // ---------- Viajes y presupuesto ----------
    public Task<RespuestaApi<List<ViajeListaDto>>> ListarViajesAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<ViajeListaDto>>(HttpMethod.Get, "api/viajes", token, null, ct);

    public Task<RespuestaApi<PresupuestoDto>> ObtenerPresupuestoAsync(string token, int viajeId, CancellationToken ct) =>
        EnviarAsync<PresupuestoDto>(HttpMethod.Get, $"api/viajes/{viajeId}", token, null, ct);

    public Task<RespuestaApi<ViajeListaDto>> CrearViajeAsync(
        string token, GuardarViajeRequest solicitud, CancellationToken ct) =>
        EnviarAsync<ViajeListaDto>(HttpMethod.Post, "api/viajes", token, solicitud, ct);

    public Task<RespuestaApi<ViajeListaDto>> ActualizarViajeAsync(
        string token, int viajeId, GuardarViajeRequest solicitud, CancellationToken ct) =>
        EnviarAsync<ViajeListaDto>(HttpMethod.Put, $"api/viajes/{viajeId}", token, solicitud, ct);

    public Task<RespuestaApi<bool>> EliminarViajeAsync(string token, int viajeId, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Delete, $"api/viajes/{viajeId}", token, null, ct);

    public Task<RespuestaApi<bool>> AgregarGastoAsync(
        string token, int viajeId, GuardarGastoRequest solicitud, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Post, $"api/viajes/{viajeId}/gastos", token, solicitud, ct);

    public Task<RespuestaApi<bool>> ActualizarGastoAsync(
        string token, int viajeId, int gastoId, GuardarGastoRequest solicitud, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Put, $"api/viajes/{viajeId}/gastos/{gastoId}", token, solicitud, ct);

    public Task<RespuestaApi<bool>> EliminarGastoAsync(string token, int viajeId, int gastoId, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Delete, $"api/viajes/{viajeId}/gastos/{gastoId}", token, null, ct);

    // ---------- Roles ----------
    public Task<RespuestaApi<List<RolListaDto>>> ListarRolesAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<RolListaDto>>(HttpMethod.Get, "api/roles", token, null, ct);

    public Task<RespuestaApi<List<PermisoDto>>> ListarPermisosAsync(string token, CancellationToken ct) =>
        EnviarAsync<List<PermisoDto>>(HttpMethod.Get, "api/roles/permisos", token, null, ct);

    public Task<RespuestaApi<RolDetalleDto>> ObtenerRolAsync(string token, int id, CancellationToken ct) =>
        EnviarAsync<RolDetalleDto>(HttpMethod.Get, $"api/roles/{id}", token, null, ct);

    public Task<RespuestaApi<RolDetalleDto>> CrearRolAsync(
        string token, GuardarRolRequest solicitud, CancellationToken ct) =>
        EnviarAsync<RolDetalleDto>(HttpMethod.Post, "api/roles", token, solicitud, ct);

    public Task<RespuestaApi<RolDetalleDto>> ActualizarRolAsync(
        string token, int id, GuardarRolRequest solicitud, CancellationToken ct) =>
        EnviarAsync<RolDetalleDto>(HttpMethod.Put, $"api/roles/{id}", token, solicitud, ct);

    public Task<RespuestaApi<bool>> CambiarEstadoRolAsync(
        string token, int id, bool activo, CancellationToken ct) =>
        EnviarAsync<bool>(HttpMethod.Post,
            $"api/roles/{id}/{(activo ? "activar" : "desactivar")}", token, null, ct);

    private async Task<RespuestaApi<T>> EnviarAsync<T>(
        HttpMethod metodo, string ruta, string? token, object? cuerpo, CancellationToken ct)
    {
        try
        {
            using var solicitud = new HttpRequestMessage(metodo, ruta);

            // El token pertenece a esta petición. No lo ponemos en DefaultRequestHeaders.
            if (!string.IsNullOrEmpty(token))
                solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            if (cuerpo is not null)
                solicitud.Content = JsonContent.Create(cuerpo, cuerpo.GetType());

            using var respuesta = await http.SendAsync(solicitud, ct);

            if (respuesta.IsSuccessStatusCode)
            {
                var datos = await respuesta.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
                return new RespuestaApi<T> { Estado = respuesta.StatusCode, Datos = datos };
            }

            // Solo se lee el mensaje que arma la API para conflictos y datos inválidos.
            string? mensaje = null;
            try
            {
                var error = await respuesta.Content.ReadFromJsonAsync<ErrorApi>(cancellationToken: ct);
                mensaje = error?.Mensaje;
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
            }

            return new RespuestaApi<T> { Estado = respuesta.StatusCode, Mensaje = mensaje };
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            (ex is HttpRequestException or TaskCanceledException or JsonException))
        {
            return new RespuestaApi<T>
            {
                Estado = HttpStatusCode.ServiceUnavailable,
                Mensaje = "No se pudo comunicar con la API de WellRoute."
            };
        }
    }

    private sealed class ErrorApi
    {
        public string? Mensaje { get; set; }
    }
}

public sealed class RespuestaApi<T>
{
    public HttpStatusCode Estado { get; init; }

    public T? Datos { get; init; }

    public string? Mensaje { get; init; }

    public bool Exitosa => (int)Estado is >= 200 and < 300;
}
