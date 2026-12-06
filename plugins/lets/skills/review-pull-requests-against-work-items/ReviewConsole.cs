using System;
using System.Collections.Generic;
using Codex.Review;

internal static class ReviewConsole
{
    private static int Main(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < args.Length; i++)
        {
            string key = args[i];
            string value;
            if (key.Equals("-Stdin", StringComparison.OrdinalIgnoreCase))
                value = "-";
            else if ((key.Equals("-InputFile", StringComparison.OrdinalIgnoreCase) ||
                      key.Equals("-Format", StringComparison.OrdinalIgnoreCase) ||
                      key.Equals("-OutputRoot", StringComparison.OrdinalIgnoreCase)) &&
                     i + 1 < args.Length && !String.IsNullOrEmpty(args[i + 1]))
                value = args[++i];
            else
                return Usage();

            if (!options.TryAdd(key, value))
                return Usage();
        }

        bool file = options.TryGetValue("-InputFile", out string input);
        if (file == options.ContainsKey("-Stdin") || input == "-")
            return Usage();

        string format = options.GetValueOrDefault("-Format", "Json");
        if (format.Equals("Json", StringComparison.OrdinalIgnoreCase))
            format = "Json";
        else if (format.Equals("Text", StringComparison.OrdinalIgnoreCase))
            format = "Text";
        else if (format.Equals("Html", StringComparison.OrdinalIgnoreCase))
            format = "Html";
        else
            return Usage();

        return ReviewBatch.Run(file ? input : "-", format, options.GetValueOrDefault("-OutputRoot"),
            Console.OpenStandardOutput(), Console.Error);
    }

    private static int Usage()
    {
        Console.Error.WriteLine("BATCH_USAGE Supply InputFile or Stdin, an optional Json, Text or Html format, and an optional OutputRoot.");
        return 1;
    }
}
