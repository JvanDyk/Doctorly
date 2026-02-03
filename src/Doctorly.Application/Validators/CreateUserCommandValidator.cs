using System.Text.RegularExpressions;
using Doctorly.Application.Commands;
using FluentValidation;

namespace Doctorly.Application.Validators
{
    public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        public CreateUserCommandValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required")
                .MaximumLength(200).WithMessage("Full name cannot exceed 200 characters");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Invalid email format")
                .MaximumLength(320).WithMessage("Email cannot exceed 320 characters");

            RuleFor(x => x.PhoneNumber)
                .MaximumLength(20).WithMessage("Phone number cannot exceed 20 characters")
                .Matches(new Regex("^\\+?[0-9]+$", RegexOptions.Compiled))
                .WithMessage("Phone number must contain only digits, optionally starting with +")
                .When(x => !string.IsNullOrEmpty(x.PhoneNumber));
        }
    }
}
