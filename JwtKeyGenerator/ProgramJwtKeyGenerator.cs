using System.Security.Cryptography;

var bytes = RandomNumberGenerator.GetBytes(48);
Console.WriteLine(Convert.ToBase64String(bytes));
