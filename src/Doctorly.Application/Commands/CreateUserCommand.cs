using System;

namespace Doctorly.Application.Commands
{
    public class CreateUserCommand
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
    }
}
