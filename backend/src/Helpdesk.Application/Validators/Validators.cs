using FluentValidation;
using Helpdesk.Application.Dtos;

namespace Helpdesk.Application.Validators;
/// <summary>
/// regla de validacion para la creacion de tickets, se valida que el titulo y la descripcion no esten vacios y que tengan una longitud minima y maxima, ademas se valida que la prioridad sea un valor valido
/// </summary>
public sealed class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketRequestValidator()
    {
        RuleFor(x => x.Title).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El título es obligatorio.")
            .Length(5, 120).WithMessage("El título debe tener entre 5 y 120 caracteres.");

        RuleFor(x => x.Description).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .Length(10, 2000).WithMessage("La descripción debe tener entre 10 y 2000 caracteres.");

        RuleFor(x => x.Priority).IsInEnum().WithMessage("La prioridad no es válida.");
    }
}

/// <summary>
/// regla de validacion para la actualizacion de tickets, se valida que el titulo y la descripcion no esten vacios y que tengan una longitud minima y maxima, ademas se valida que la prioridad sea un valor valido
/// </summary>
public sealed class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator()
    {
        RuleFor(x => x.Title).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El título es obligatorio.")
            .Length(5, 120).WithMessage("El título debe tener entre 5 y 120 caracteres.");

        RuleFor(x => x.Description).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .Length(10, 2000).WithMessage("La descripción debe tener entre 10 y 2000 caracteres.");

        RuleFor(x => x.Priority).IsInEnum().WithMessage("La prioridad no es válida.");
    }
}
/// <summary>
///     regla de validacion para el cambio de estado de tickets, se valida que el estado sea un valor valido
/// </summary>
public sealed class ChangeStatusRequestValidator : AbstractValidator<ChangeStatusRequest>
{
    public ChangeStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum().WithMessage("El estado no es válido.");
    }
}
/// <summary>
///   regla de validacion para la creacion de comentarios, se valida que el comentario no este vacio y que tenga una longitud minima y maxima
/// </summary>
public sealed class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.Text).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El comentario es obligatorio.")
            .Length(2, 1000).WithMessage("El comentario debe tener entre 2 y 1000 caracteres.");
    }
}
/// <summary>
///     regla de validacion para la consulta de tickets, se valida que la pagina sea mayor o igual a 1, que el tamaño de pagina este entre 1 y 100, que la busqueda tenga una longitud maxima de 100 caracteres y que el campo de ordenamiento sea uno de los campos permitidos
/// </summary>
public sealed class TicketQueryValidator : AbstractValidator<TicketQuery>
{
    public TicketQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1)
            .WithMessage("La página debe ser 1 o mayor.");

        RuleFor(x => x.PageSize).InclusiveBetween(1, 100)
            .WithMessage("El tamaño de página debe estar entre 1 y 100.");

        RuleFor(x => x.Q).MaximumLength(100)
            .WithMessage("La búsqueda admite hasta 100 caracteres.");

        RuleFor(x => x.SortBy).Must(field => TicketSortFields.All.Contains(field))
            .WithMessage($"Orden no válido. Valores permitidos: {string.Join(", ", TicketSortFields.All)}.");
    }
}
/// <summary>
///   regla de validacion para el login, se valida que el email y la contraseña no esten vacios y que tengan una longitud minima y maxima, ademas se valida que el email sea un email valido
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El email es obligatorio.")
            .MaximumLength(255).WithMessage("El email es demasiado largo.")
            .EmailAddress().WithMessage("El email no es válido.");

        RuleFor(x => x.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MaximumLength(200).WithMessage("La contraseña es demasiado larga.");
    }
}