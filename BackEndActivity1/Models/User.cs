using System;

namespace BackEndActivity1.Models;

public record User(int Id, string Name, string Email);

public record CreateUserDto(string Name, string Email);
