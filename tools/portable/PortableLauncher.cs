using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;

internal static class PortableLauncher
{
    private const int Port = 5217;
    private const string Address = "http://127.0.0.1:5217";
    private const string Identity = "DnD Character Sheet portable";
    private static readonly string Root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app") + Path.DirectorySeparatorChar;

    private static readonly object RepositoryLock = new object();
    private static readonly string RepositoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DnD Character Sheet", "repository.json");
    private static string repositoryVersion = Guid.NewGuid().ToString("N");
    private const int MaxRepositoryBytes = 16 * 1024 * 1024;

    private static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { ".html", "text/html; charset=utf-8" }, { ".css", "text/css; charset=utf-8" },
        { ".js", "text/javascript; charset=utf-8" }, { ".mjs", "text/javascript; charset=utf-8" },
        { ".json", "application/json" }, { ".wasm", "application/wasm" }, { ".png", "image/png" },
        { ".svg", "image/svg+xml" }, { ".ico", "image/x-icon" }, { ".woff2", "font/woff2" },
        { ".woff", "font/woff" }, { ".webp", "image/webp" }
    };

    private static int Main()
    {
        Console.Title = Identity;
        if (!File.Exists(Path.Combine(Root, "index.html")))
            return ReportError("The app folder is missing. Extract the entire ZIP before starting the launcher.");

        var args = Environment.GetCommandLineArgs();
        var lan = Array.IndexOf(args, "--lan") >= 0;
        var listener = new TcpListener(lan ? IPAddress.Any : IPAddress.Loopback, Port);
        listener.ExclusiveAddressUse = true;
        try
        {
            listener.Start();
        }
        catch (SocketException)
        {
            if (IsAlreadyRunning())
            {
                if (lan)
                    return ReportError("Close the running Character Sheet launcher before starting Wi-Fi mode.");
                if (Array.IndexOf(args, "--no-browser") < 0)
                    OpenBrowser();
                return 0;
            }
            return ReportError("Port " + Port + " is busy. Close the app using it and launch again. This address stays fixed so your saves remain available.");
        }

        Console.WriteLine(Identity);
        Console.WriteLine("Open " + Address + " in your browser.");
        Console.WriteLine("Keep this window open while using the app. Close it to stop the app.");
        if (lan)
        {
            try { ShowLanAddresses(); }
            catch (NetworkInformationException) { Console.WriteLine("Use the laptop's IPv4 address to connect."); }
        }
        if (Array.IndexOf(args, "--no-browser") < 0)
            OpenBrowser();

        try
        {
            while (true)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch (SocketException error)
                {
                    Console.Error.WriteLine("Accept failed, retrying: " + error.SocketErrorCode);
                    Thread.Sleep(250);
                    continue;
                }
                ThreadPool.QueueUserWorkItem(delegate
                {
                    // Unhandled ThreadPool exceptions otherwise terminate the entire host.
                    try { Serve(client); }
                    catch (Exception error) { Console.Error.WriteLine("Request failed: " + error.GetType().Name); }
                });
            }
        }
        finally
        {
            listener.Stop();
        }
    }

    private static void ShowLanAddresses()
    {
        Console.WriteLine("Wi-Fi mode: open the laptop's network address in Safari on devices on the same network.");
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                (adapter.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 &&
                 adapter.NetworkInterfaceType != NetworkInterfaceType.Ethernet))
                continue;

            foreach (var entry in adapter.GetIPProperties().UnicastAddresses)
            {
                var ip = entry.Address;
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    Console.WriteLine("  " + adapter.Name + ": http://" + ip + ":" + Port + "/");
            }
        }
    }

    private static bool IsAlreadyRunning()
    {
        try
        {
            var request = WebRequest.CreateHttp(Address + "/__portable");
            request.Proxy = null;
            request.Timeout = 1500;
            using (var response = request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return reader.ReadLine() == Identity;
        }
        catch (WebException)
        {
            return false;
        }
    }

    private static void OpenBrowser()
    {
        try { Process.Start(new ProcessStartInfo(Address + "/") { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { Console.WriteLine("Please open " + Address + " manually."); }
    }

    private static int ReportError(string message)
    {
        Console.Error.WriteLine(message);
        Console.WriteLine("Press Enter to exit.");
        Console.ReadLine();
        return 1;
    }

    private static void Serve(TcpClient client)
    {
        using (client)
        {
            client.ReceiveTimeout = 5000;
            client.SendTimeout = 5000;
            try
            {
                using (var stream = client.GetStream())
                {
                    var header = ReadHeader(stream);
                    if (header == null) return;
                    var request = header.Split(new[] { "\r\n" }, StringSplitOptions.None)[0].Split(' ');
                    if (request.Length != 3) return;
                    var head = request[0] == "HEAD";
                    var path = Uri.UnescapeDataString(request[1].Split('?')[0]);
                    if (path == "/__shutdown")
                    {
                        ServeShutdown(stream, client, request[0], header);
                        return;
                    }
                    if (path == "/__repository" || path == "/__presence" || path.StartsWith("/__journal/"))
                    {
                        var host = Header(header, "Host");
                        var local = (IPEndPoint)client.Client.LocalEndPoint;
                        if (host == local.Address + ":" + Port ||
                            IPAddress.IsLoopback(local.Address) && host.Equals("localhost:" + Port, StringComparison.OrdinalIgnoreCase))
                        {
                            if (path == "/__presence") ServePresence(stream, request[0], header);
                            else if (path.StartsWith("/__journal/")) ServeJournal(stream, request[0], header, path.Substring(11));
                            else ServeRepository(stream, request[0], header);
                        }
                        else
                            SendText(stream, "403 Forbidden", "Use the launcher address.", head);
                        return;
                    }
                    if (request[0] != "GET" && !head)
                    {
                        SendText(stream, "405 Method Not Allowed", "Use GET or HEAD.", false);
                        return;
                    }

                    if (path == "/__portable")
                    {
                        SendText(stream, "200 OK", Identity, head);
                        return;
                    }

                    var file = ResolveFile(path);
                    if (file == null || !File.Exists(file))
                    {
                        SendText(stream, "404 Not Found", "File not found.", head);
                        return;
                    }

                    string type;
                    if (!MimeTypes.TryGetValue(Path.GetExtension(file), out type))
                        type = "application/octet-stream";
                    using (var content = File.OpenRead(file))
                    {
                        WriteHeaders(stream, "200 OK", type, content.Length);
                        if (!head) content.CopyTo(stream);
                    }
                }
            }
            catch (IOException error) { Console.Error.WriteLine("I/O failure: " + error.Message); }
            catch (ArgumentException) { }
            catch (SocketException) { }
        }
    }

    // Per-tab leases are intentionally separate from the repository and its backup history.
    private static readonly Dictionary<Guid, Tuple<Guid, DateTime>> Presence = new Dictionary<Guid, Tuple<Guid, DateTime>>();
    private static void ServePresence(Stream stream, string method, string header)
    {
        Guid tab, character;
        if (method != "POST" || !Guid.TryParse(Header(header, "X-Table-Tab"), out tab) ||
            !Guid.TryParse(Header(header, "X-Table-Sheet"), out character))
        {
            SendText(stream, "400 Bad Request", "Invalid presence request.", false);
            return;
        }
        var ids = new HashSet<Guid>();
        lock (Presence)
        {
            var now = DateTime.UtcNow;
            foreach (var key in new List<Guid>(Presence.Keys))
                if (Presence[key].Item2 <= now) Presence.Remove(key);
            if (character == Guid.Empty) Presence.Remove(tab);
            else Presence[tab] = Tuple.Create(character, now.AddSeconds(16));
            foreach (var value in Presence.Values) ids.Add(value.Item1);
        }
        SendText(stream, "200 OK", "online:" + string.Join(",", ids), false);
    }

    private static string Header(string header, string name)
    {
        foreach (var line in header.Split(new[] { "\r\n" }, StringSplitOptions.None))
            if (line.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))
                return line.Substring(name.Length + 1).Trim();
        return "";
    }

    private static void ServeShutdown(Stream stream, TcpClient client, string method, string header)
    {
        var peer = (IPEndPoint)client.Client.RemoteEndPoint;
        var host = Header(header, "Host");
        if (!IPAddress.IsLoopback(peer.Address) ||
            (host != "127.0.0.1:" + Port && !host.Equals("localhost:" + Port, StringComparison.OrdinalIgnoreCase)))
        {
            SendText(stream, "403 Forbidden", "Shutdown is available on the host laptop.", method == "HEAD");
            return;
        }

        if (method == "GET")
        {
            SendText(stream, "200 OK", "portable-shutdown-ready", false);
            return;
        }

        if (method != "POST" || Header(header, "X-DnD-Shutdown") != "1" ||
            Header(header, "Origin") != "http://" + host)
        {
            SendText(stream, "403 Forbidden", "Open Settings on the host laptop to shut down.", method == "HEAD");
            return;
        }

        lock (RepositoryLock)
        {
            SendText(stream, "200 OK", "Launcher stopped.", false);
            stream.Flush();
            Environment.Exit(0);
        }
    }

    // A journal owns a separate Yjs snapshot. Revision checks let clients
    // merge concurrent edits without locking the character repository.
    private static readonly object JournalLock = new object();
    private static readonly Dictionary<Guid, string> JournalTags = new Dictionary<Guid, string>();
    private static readonly Dictionary<Guid, Tuple<Guid, DateTime>> JournalReaders = new Dictionary<Guid, Tuple<Guid, DateTime>>();

    private static void ServeJournal(Stream stream, string method, string header, string room)
    {
        Guid id, tab;
        if (!Guid.TryParseExact(room, "N", out id) || !Guid.TryParseExact(Header(header, "X-Journal-Tab"), "N", out tab))
        {
            SendText(stream, "400 Bad Request", "Invalid journal.", false);
            return;
        }
        byte[] incoming = null;
        if (method == "PUT")
        {
            int length;
            if (!int.TryParse(Header(header, "Content-Length"), out length) || length < 2 || length > MaxRepositoryBytes)
            {
                SendText(stream, "413 Payload Too Large", "Journal exceeds 16 MB.", false);
                return;
            }
            incoming = new byte[length];
            for (int offset = 0; offset < length;)
            {
                var read = stream.Read(incoming, offset, length - offset);
                if (read == 0) return;
                offset += read;
            }
        }
        else if (method != "GET")
        {
            SendText(stream, "405 Method Not Allowed", "Use GET or PUT.", false);
            return;
        }
        var folder = Path.Combine(Path.GetDirectoryName(RepositoryPath), "Journals");
        var file = Path.Combine(folder, id.ToString("N") + ".yjs");
        byte[] content = null;
        string tag, status = "200 OK";
        int count = 0;
        lock (JournalLock)
        {
            var now = DateTime.UtcNow;
            foreach (var key in new List<Guid>(JournalReaders.Keys))
                if (JournalReaders[key].Item2 <= now) JournalReaders.Remove(key);
            JournalReaders[tab] = Tuple.Create(id, now.AddSeconds(12));
            foreach (var reader in JournalReaders.Values) if (reader.Item1 == id) count++;
            if (!JournalTags.TryGetValue(id, out tag)) JournalTags[id] = tag = "\"" + Guid.NewGuid().ToString("N") + "\"";
            if (incoming == null)
            {
                if (Header(header, "If-None-Match") == tag) status = "304 Not Modified";
                else if (File.Exists(file)) content = File.ReadAllBytes(file);
            }
            else if (Header(header, "If-Match") != tag) status = "412 Precondition Failed";
            else
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(file + ".tmp", incoming);
                if (File.Exists(file)) File.Replace(file + ".tmp", file, file + ".previous");
                else File.Move(file + ".tmp", file);
                JournalTags[id] = tag = "\"" + Guid.NewGuid().ToString("N") + "\"";
            }
        }
        WriteHeaders(stream, status, "application/octet-stream", content == null ? 0 : content.Length,
            "ETag: " + tag + "\r\nX-Journal-Readers: " + count + "\r\n");
        if (content != null) stream.Write(content, 0, content.Length);
    }

    private static void ServeRepository(Stream stream, string method, string header)
    {
        if (method == "GET")
        {
            // Capture an atomic snapshot, then release the lock before any network I/O.
            byte[] data = null;
            string tag;
            lock (RepositoryLock)
            {
                tag = "\"" + repositoryVersion + "\"";
                if (Header(header, "If-None-Match") != tag)
                    data = File.Exists(RepositoryPath) ? File.ReadAllBytes(RepositoryPath) : Encoding.UTF8.GetBytes("{}");
            }
            if (data == null)
                WriteHeaders(stream, "304 Not Modified", "application/json", 0);
            else
            {
                WriteHeaders(stream, "200 OK", "application/json", data.Length, "ETag: " + tag + "\r\n");
                stream.Write(data, 0, data.Length);
            }
            return;
        }

        int length;
        if (method != "PUT" || Header(header, "X-DnD-Repository") != "1" ||
            Header(header, "Content-Type") != "application/json" ||
            !int.TryParse(Header(header, "Content-Length"), out length) || length < 2 || length > MaxRepositoryBytes)
        {
            SendText(stream, "400 Bad Request", "Invalid repository request.", false);
            return;
        }

        var bytes = new byte[length];
        for (var offset = 0; offset < bytes.Length;)
        {
            var read = stream.Read(bytes, offset, bytes.Length - offset);
            if (read == 0) return;
            offset += read;
        }

        if (!IsRepositoryObject(bytes))
        {
            SendText(stream, "400 Bad Request", "Expected a valid JSON repository object.", false);
            return;
        }

        var saved = false;
        lock (RepositoryLock)
        {
            if (Header(header, "If-Match") == "\"" + repositoryVersion + "\"")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(RepositoryPath));
                var temporary = RepositoryPath + ".tmp";
                File.WriteAllBytes(temporary, bytes);
                if (File.Exists(RepositoryPath))
                {
                    // Retain complete recovery points outside the live repository.
                    var backup = RepositoryPath + ".previous";
                    // Windows can briefly hold either file open. Retry only while
                    // both sides of the atomic replacement still exist.
                    for (int retry = 0; ; retry++)
                    {
                        try
                        {
                            File.Replace(temporary, RepositoryPath, backup);
                            break;
                        }
                        catch (IOException)
                        {
                            if (retry >= 4 || !File.Exists(temporary) || !File.Exists(RepositoryPath)) throw;
                            Thread.Sleep(25 << retry);
                        }
                    }
                }
                else
                    File.Move(temporary, RepositoryPath);
                repositoryVersion = Guid.NewGuid().ToString("N");
                saved = true;
            }
        }
        if (saved) SendText(stream, "200 OK", "Saved.", false);
        else SendText(stream, "412 Precondition Failed", "The repository changed.", false);
    }

    private static bool IsRepositoryObject(byte[] bytes)
    {
        try
        {
            var json = new UTF8Encoding(false, true).GetString(bytes);
            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer
            {
                MaxJsonLength = MaxRepositoryBytes
            };
            var records = serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (records == null) return false;
            foreach (var record in records)
            {
                var key = record.Key;
                if (!(record.Value is string) ||
                    !(key.StartsWith("dnd-character-sheet:character:", StringComparison.Ordinal) ||
                      key.StartsWith("dnd-character-sheet:history:", StringComparison.Ordinal) ||
                      key.StartsWith("dnd-character-sheet:custom-spell:", StringComparison.Ordinal) ||
                      key == "dnd-character-sheet:group-inventory" ||
                      key.StartsWith("dnd-character-sheet:group-inventory:", StringComparison.Ordinal)))
                    return false;
            }
            return true;
        }
        catch (ArgumentException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    private static string ResolveFile(string path)
    {
        if (!path.StartsWith("/", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal) ||
            path.IndexOfAny(new[] { '\\', ':', '\0' }) >= 0)
            return null;

        var relative = path.Substring(1).Replace('/', Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(Path.Combine(Root, relative));
        if (!full.StartsWith(Root, StringComparison.OrdinalIgnoreCase))
            return null;
        if (File.Exists(full))
            return full;

        // Blazor owns extensionless navigation routes, including saved character links.
        return Path.GetExtension(path).Length == 0 ? Path.Combine(Root, "index.html") : null;
    }

    private static string ReadHeader(Stream stream)
    {
        var data = new byte[16384];
        for (var length = 0; length < data.Length; length++)
        {
            var value = stream.ReadByte();
            if (value < 0) return null;
            data[length] = (byte)value;
            if (length >= 3 && data[length - 3] == 13 && data[length - 2] == 10 && data[length - 1] == 13 && value == 10)
                return Encoding.ASCII.GetString(data, 0, length + 1);
        }
        return null;
    }

    private static void SendText(Stream stream, string status, string message, bool head)
    {
        var bytes = Encoding.UTF8.GetBytes(message);
        WriteHeaders(stream, status, "text/plain; charset=utf-8", bytes.Length);
        if (!head) stream.Write(bytes, 0, bytes.Length);
    }

    private static void WriteHeaders(Stream stream, string status, string type, long length, string extraHeaders = "")
    {
        var bytes = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: " + type +
            "\r\nContent-Length: " + length + "\r\nCache-Control: no-store\r\n" + extraHeaders + "Connection: close\r\n\r\n");
        stream.Write(bytes, 0, bytes.Length);
    }
}
