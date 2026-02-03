using Doctorly.Application.Commands;
using FluentValidation;

namespace Doctorly.Application.Validators
{
    public class RespondToEventCommandValidator : AbstractValidator<RespondToEventCommand>
    {
        public RespondToEventCommandValidator()
        {
            RuleFor(x => x.EventId)
                .NotEmpty().WithMessage("Event ID is required");

            RuleFor(x => x.UserId)
                .NotEmpty().WithMessage("User ID is required");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Invalid attendance status");
        }
    }
}
