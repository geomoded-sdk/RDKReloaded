using RdkReloaded.Experience;
using RdkReloaded.Discovery;
using RdkReloaded.Patching;

return await RunAsync(args);

static async Task<int> RunAsync(string[] args)
{
    if (args.Length >= 3 && args[0].Equals("patch", StringComparison.OrdinalIgnoreCase))
    {
        var service = new PatchService();
        var result = await service.ExecuteAsync(args[1], args[2], new VerifiedCopyOperation(), new Progress<PatchProgress>(PrintProgress));
        Console.WriteLine($"{result.Status}: {result.Message}");
        foreach (var entry in result.Log) Console.WriteLine(entry);
        return result.Success ? 0 : 1;
    }

    if (args.Length == 2 && args[0].Equals("inspect", StringComparison.OrdinalIgnoreCase))
    {
        var session = new PatcherSession();
        var file = session.SelectInput(args[1]);
        Console.WriteLine("RDK RELOADED • XEX PATCHER");
        Console.WriteLine($"Input:     {file.FullPath}");
        Console.WriteLine($"Size:      {file.SizeBytes:N0} bytes");
        Console.WriteLine($"Integrity: {file.Integrity} — {file.Detail}");
        Console.WriteLine($"SHA-256:   {file.Sha256}");
        Console.WriteLine($"Operation: {session.SelectedOperation.DisplayName}");
        Console.WriteLine($"Safety:    {session.SelectedOperation.SafetyNotice}");
        Console.WriteLine($"Output:    {session.OutputPath ?? "Unavailable until a valid XEX2 input is selected."}");
        return file.CanSafelyProcess ? 0 : 1;
    }

    if (args.Length == 1 && args[0].Equals("installer-demo", StringComparison.OrdinalIgnoreCase))
    {
        RunInstallerDemo();
        return 0;
    }

    if (args.Length == 1 && args[0].Equals("dashboard-demo", StringComparison.OrdinalIgnoreCase))
    {
        RunDashboardDemo();
        return 0;
    }

    if (args.Length == 1 && args[0].Equals("library-demo", StringComparison.OrdinalIgnoreCase))
    {
        RunLibraryDemo();
        return 0;
    }

    if (args.Length == 2 && args[0].Equals("emit-xbox360-ui-header", StringComparison.OrdinalIgnoreCase))
    {
        var path = Path.GetFullPath(args[1]);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(path, Xbox360UiData.ToCHeader());
        Console.WriteLine($"Wrote {path}");
        return 0;
    }

    if (args.Length >= 2 && args[0].Equals("scan", StringComparison.OrdinalIgnoreCase))
    {
        var refresh = args.Any(argument => argument.Equals("--refresh", StringComparison.OrdinalIgnoreCase));
        var scanLocations = args.Skip(1).Where(argument => !argument.StartsWith("--", StringComparison.Ordinal)).ToArray();
        var cachePath = Path.Combine(Environment.CurrentDirectory, ".rdk", "library-cache.json");
        var result = await new HostLibraryDiscovery().LoadOrScanAsync(scanLocations, cachePath, refresh);
        Console.WriteLine($"RDK PC discovery: {result.Entries.Count} XEX2 candidate(s), {result.FilesExamined} file(s) examined{(result.FromCache ? " (cache)" : string.Empty)}.");
        foreach (var entry in result.Entries) Console.WriteLine($"  {entry.DisplayName} | {entry.SizeBytes:N0} bytes | {entry.Availability}\n    {entry.FullPath}");
        foreach (var message in result.Messages) Console.WriteLine("  " + message);
        return 0;
    }

    if (args.Length == 1 && args[0].Equals("pc-dashboard", StringComparison.OrdinalIgnoreCase))
    {
        RunPcDashboard();
        return 0;
    }

    Console.WriteLine("RDK Reloaded development host");
    Console.WriteLine("  inspect <source.xex>                       Show safe patcher file-information panel");
    Console.WriteLine("  patch <source.xex> <separate-output.xex>  Create a verified development copy");
    Console.WriteLine("  installer-demo                            Render installer state progression");
    Console.WriteLine("  dashboard-demo                            Render dashboard / controller model");
    Console.WriteLine("  library-demo                              Render PC library presentation model");
    Console.WriteLine("  scan <folder> [--refresh]                 Discover XEX2 candidates in selected PC folders");
    Console.WriteLine("  pc-dashboard                              Run the keyboard-controlled PC dashboard host");
    return 0;
}

static void PrintProgress(PatchProgress progress) => Console.WriteLine($"[{progress.Percent,3}%] {progress.Status}: {progress.Message}");

static void RunInstallerDemo()
{
    var installer = new InstallerExperience { VisualTransitionDuration = TimeSpan.Zero, DarkTransitionDuration = TimeSpan.Zero, PreparationDuration = TimeSpan.Zero };
    PrintInstaller(installer.Frame);
    installer.Handle(InputButton.Confirm);
    installer.Update(TimeSpan.Zero); PrintInstaller(installer.Frame);
    installer.Update(TimeSpan.Zero); PrintInstaller(installer.Frame);
    installer.Handle(InputButton.Confirm); PrintInstaller(installer.Frame);
    installer.Update(TimeSpan.Zero); PrintInstaller(installer.Frame);
    installer.Update(TimeSpan.FromSeconds(8)); PrintInstaller(installer.Frame);
}

static void PrintInstaller(InstallerFrame frame) => Console.WriteLine($"{frame.Stage,-18} {frame.ProgressPercent,3}% | {frame.Status}");

static void RunDashboardDemo()
{
    var dashboard = new Dashboard();
    PrintDashboard(dashboard.Frame);
    dashboard.Handle(InputButton.Right); PrintDashboard(dashboard.Frame);
    dashboard.Handle(InputButton.QuickMenu); PrintDashboard(dashboard.Frame);
    dashboard.Handle(InputButton.Down); dashboard.Handle(InputButton.Down); dashboard.Handle(InputButton.Confirm); PrintDashboard(dashboard.Frame);
    dashboard.Handle(InputButton.SecretAbout); PrintDashboard(dashboard.Frame);
}

static void RunLibraryDemo()
{
    var library = new LibraryPresentation();
    PrintLibrary(library.Frame);
    library.ToggleFavorite("host-patcher");
    library.SetSearchQuery("patch");
    PrintLibrary(library.Frame);
}

static void RunPcDashboard()
{
    if (Console.IsInputRedirected)
    {
        Console.Error.WriteLine("The interactive PC dashboard requires an attached keyboard console.");
        return;
    }
    var dashboard = new Dashboard();
    var input = new InputRouter();
    while (true)
    {
        if (!Console.IsOutputRedirected) Console.Clear();
        RenderPcDashboard(dashboard.Frame);
        Console.WriteLine("\nControls: arrows/WASD navigate • Enter select • Tab quick menu • H disclosure • Esc back • Q quit");
        var key = Console.ReadKey(intercept: true).Key;
        if (key == ConsoleKey.Q) return;
        dashboard.Handle(input.FromKeyboard(key));
    }
}

static void RenderPcDashboard(DashboardFrame frame)
{
    var originalForeground = Console.ForegroundColor;
    var originalBackground = Console.BackgroundColor;
    Console.BackgroundColor = ConsoleColor.Black;
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("RDK RELOADED");
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("PC DEVELOPMENT DASHBOARD  |  " + frame.SystemStatus);
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("\n" + string.Join("  ", Enum.GetValues<DashboardSection>().Select(section => section == frame.Section ? $"[{section.ToString().ToUpperInvariant()}]" : section.ToString().ToUpperInvariant())));
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(new string('=', 68));
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("SECTION: " + frame.Section.ToString().ToUpperInvariant());
    for (var index = 0; index < frame.Cards.Count; index++)
    {
        var card = frame.Cards[index];
        Console.ForegroundColor = index == frame.FocusIndex ? ConsoleColor.Green : ConsoleColor.Gray;
        Console.WriteLine($"{(index == frame.FocusIndex ? ">" : " ")} {card.Title}");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("    " + card.Subtitle + "  •  " + card.State);
    }
    if (frame.QuickMenuOpen)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\nQUICK MENU");
        for (var index = 0; index < frame.Guide.Entries.Count; index++)
        {
            var entry = frame.Guide.Entries[index];
            Console.ForegroundColor = index == frame.Guide.FocusIndex ? ConsoleColor.Green : ConsoleColor.White;
            Console.WriteLine($"{(index == frame.Guide.FocusIndex ? ">" : " ")} {entry.Title} — {entry.Detail}");
        }
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(frame.Guide.Hint);
    }
    if (frame.Notice is not null) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine("\nSTATUS: " + frame.Notice); }
    if (frame.HiddenAboutOpen)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\nRDK Reloaded is independent, inspired by modern console interfaces; not affiliated with Microsoft.");
    }
    Console.ForegroundColor = originalForeground;
    Console.BackgroundColor = originalBackground;
}

static void PrintDashboard(DashboardFrame frame)
{
    Console.WriteLine($"\nRDK RELOADED | {frame.Section} | {frame.SystemStatus}");
    for (var index = 0; index < frame.Cards.Count; index++)
    {
        var card = frame.Cards[index];
        Console.WriteLine($"  {(index == frame.FocusIndex ? '>' : ' ')} {card.Title}: {card.Subtitle} [{card.State}]");
    }
    if (frame.QuickMenuOpen)
    {
        Console.WriteLine("  QUICK MENU");
        for (var index = 0; index < frame.Guide.Entries.Count; index++)
        {
            var entry = frame.Guide.Entries[index];
            Console.WriteLine($"  {(index == frame.Guide.FocusIndex ? '>' : ' ')} {entry.Title} — {entry.Detail}");
        }
    }
    if (frame.Notice is not null) Console.WriteLine($"  STATUS: {frame.Notice}");
    if (frame.HiddenAboutOpen) Console.WriteLine("  RDK Reloaded is independent, inspired by modern console interfaces; not affiliated with Microsoft.");
}

static void PrintLibrary(LibraryFrame frame)
{
    Console.WriteLine($"\nRDK LIBRARY | Query: {frame.Query} | Category: {frame.Category ?? "All"}");
    Console.WriteLine($"  Categories: {string.Join(" • ", frame.Categories)}");
    if (frame.Entries.Count == 0) Console.WriteLine($"  {frame.EmptyMessage}");
    foreach (var entry in frame.Entries) Console.WriteLine($"  {(entry.IsFavorite ? '★' : ' ')} {entry.Title} [{entry.Kind}] — {entry.Availability}");
}
