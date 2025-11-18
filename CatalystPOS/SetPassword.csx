#r "nuget: BCrypt.Net-Next, 4.0.3"
using BCrypt.Net;
var password = "password";
var hash = BCrypt.Net.BCrypt.HashPassword(password);
Console.WriteLine(hash);
