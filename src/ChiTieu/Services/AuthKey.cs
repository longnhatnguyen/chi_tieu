using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace ChiTieu.Services;

public class AuthKey
{
	public SymmetricSecurityKey Key { get; }

	public AuthKey(string dataDir)
	{
		string path = Path.Combine(dataDir, "jwt.key");
		byte[] bytes;
		if (File.Exists(path))
		{
			bytes = Convert.FromBase64String(File.ReadAllText(path).Trim());
		}
		else
		{
			bytes = RandomNumberGenerator.GetBytes(64);
			Directory.CreateDirectory(dataDir);
			File.WriteAllText(path, Convert.ToBase64String(bytes));
		}
		Key = new SymmetricSecurityKey(bytes);
	}
}
