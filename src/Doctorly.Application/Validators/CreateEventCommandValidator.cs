using System;
using Doctorly.Application.Commands;
using FluentValidation;

namespace Doctorly.Application.Validators
{
    public class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
    {
        public CreateEventCommandValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required")
                .MaximumLength(200).WithMessage("Title cannot exceed 200 characters");

            RuleFor(x => x.Description)
                .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters");

            RuleFor(x => x.Location)
                .MaximumLength(500).WithMessage("Location cannot exceed 500 characters");

            RuleFor(x => x.StartTime)
                .NotEmpty().WithMessage("Start time is required")
                .Must(BeValidDateTime).WithMessage("Start time must be a valid date and time");

            RuleFor(x => x.EndTime)
                .NotEmpty().WithMessage("End time is required")
                .Must(BeValidDateTime).WithMessage("End time must be a valid date and time")
                .GreaterThan(x => x.StartTime).WithMessage("End time must be after start time");

            RuleFor(x => x.OrganizerId)
                .NotEmpty().WithMessage("Organizer ID is required");
        }

        private bool BeValidDateTime(DateTime dateTime)
        {
            return dateTime != default && dateTime > DateTime.MinValue;
        }
    }
}
