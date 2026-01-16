using System;
using System.IO;

class CheckPngSignature
{
    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Uso: CheckPngSignature <caminho/para/arquivo.png>");
            return 2;
        }

        var path = args[0];
        if (!File.Exists(path))
        {
            Console.WriteLine($"Arquivo não encontrado: {path}");
            return 3;
        }

        var expected = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        using var fs = File.OpenRead(path);
        var buf = new byte[8];
        if (fs.Read(buf, 0, 8) < 8)
        {
            Console.WriteLine("Arquivo muito pequeno para ser um PNG válido.");
            return 4;
        }

        for (int i = 0; i < 8; i++)
        {
            if (buf[i] != expected[i])
            {
                Console.WriteLine($"Assinatura inválida: {BitConverter.ToString(buf)}");
                return 1;
            }
        }

        Console.WriteLine("Assinatura PNG válida.");
        return 0;
    }
}