using System.ComponentModel.DataAnnotations;

namespace Gamefix.Application.DTOs;

public record UsuarioLoginDTO
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(150, ErrorMessage = "El correo electrónico no puede superar 150 caracteres.")]
    public string CorreoElectronico { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [StringLength(100, ErrorMessage = "La contraseña no puede superar 100 caracteres.")]
    public string Contrasena { get; set; } = string.Empty;
}

public record UsuarioRegistroDTO
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "La identificación no puede superar 30 caracteres.")]
    public string? Identificacion { get; set; }

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(25, MinimumLength = 8, ErrorMessage = "El teléfono debe tener entre 8 y 25 caracteres.")]
    public string Telefono { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(150, ErrorMessage = "El correo electrónico no puede superar 150 caracteres.")]
    public string CorreoElectronico { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dirección exacta es obligatoria.")]
    [StringLength(300, ErrorMessage = "La dirección exacta no puede superar 300 caracteres.")]
    public string DireccionExacta { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    [DataType(DataType.Date)]
    [CustomValidation(typeof(UsuarioRegistroDTO), nameof(ValidarFechaNacimiento))]
    public DateOnly? FechaNacimiento { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string Contrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmarContrasena { get; set; } = string.Empty;

    public static ValidationResult? ValidarFechaNacimiento(
        object? valor,
        ValidationContext _)
    {
        return valor is DateOnly fechaNacimiento &&
               fechaNacimiento > DateOnly.FromDateTime(DateTime.Today)
            ? new ValidationResult("La fecha de nacimiento no puede ser futura.")
            : ValidationResult.Success;
    }
}

public record UsuarioAutenticadoDTO
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string CorreoElectronico { get; set; } = string.Empty;
    public string RolNombre { get; set; } = string.Empty;
}

public record UsuarioRestablecimientoDTO
{
    public string Nombre { get; set; } = string.Empty;
    public string CorreoElectronico { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

public record SolicitudRestablecimientoDTO
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(150, ErrorMessage = "El correo electrónico no puede superar 150 caracteres.")]
    public string CorreoElectronico { get; set; } = string.Empty;
}

public record RestablecerContrasenaDTO
{
    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string CorreoElectronico { get; set; } = string.Empty;

    [Required]
    [StringLength(4096)]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}

public record UsuarioAdministracionDTO
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string CorreoElectronico { get; set; } = string.Empty;
    public string RolNombre { get; set; } = string.Empty;
    public string? SucursalNombre { get; set; }
}

public record UsuarioEdicionDTO
{
    public int UsuarioId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 120 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "La identificación no puede superar 30 caracteres.")]
    public string? Identificacion { get; set; }

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(25, MinimumLength = 8, ErrorMessage = "El teléfono debe tener entre 8 y 25 caracteres.")]
    public string Telefono { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [StringLength(150, ErrorMessage = "El correo electrónico no puede superar 150 caracteres.")]
    public string CorreoElectronico { get; set; } = string.Empty;

    [Required(ErrorMessage = "La dirección exacta es obligatoria.")]
    [StringLength(300, ErrorMessage = "La dirección exacta no puede superar 300 caracteres.")]
    public string DireccionExacta { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    [DataType(DataType.Date)]
    [CustomValidation(typeof(UsuarioRegistroDTO), nameof(UsuarioRegistroDTO.ValidarFechaNacimiento))]
    public DateOnly? FechaNacimiento { get; set; }

    public string RolNombre { get; set; } = string.Empty;
    public string? SucursalNombre { get; set; }
}

public record RestablecerContrasenaAdministradorDTO
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string CorreoElectronico { get; set; } = string.Empty;
    public string RolNombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme la contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}
