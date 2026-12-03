using System.Diagnostics;
using System.Reflection;
using System.Security;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Lexora.Application.Common;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace Lexora.Infrastructure.Services;

/// <summary>
/// Production-grade update service managing release discovery, asset verification,
/// automated pre-update database snapshots, and seamless Inno Setup execution.
/// </summary>
public class UpdateService : IUpdateService
{
    private readonly IDatabaseBackupService _backupService;
    private readonly ILogger<UpdateService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _repoOwner;
    private readonly string _repoName;

    public const string DefaultRepoOwner = "Nguyen-Trung-Tien";
    public const string DefaultRepoName = "Lexora";

    public UpdateService(
        IDatabaseBackupService backupService,
        ILogger<UpdateService> logger,
        HttpClient? httpClient = null,
        string? repoOwner = null,
        string? repoName = null)
    {
        _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        if (_httpClient.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Lexora-Desktop-Client");
        }
        _repoOwner = string.IsNullOrWhiteSpace(repoOwner) ? DefaultRepoOwner : repoOwner.Trim();
        _repoName = string.IsNullOrWhiteSpace(repoName) ? DefaultRepoName : repoName.Trim();
    }

    private static bool IsTrustedGitHubUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var host = uri.Host;
        return string.Equals(host, "github.com", StringComparison.OrdinalIgnoreCase)
            || string.Equals(host, "api.github.com", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);
    }

    private static void AttachAuthHeader(HttpRequestMessage request)
    {
        if (!IsTrustedGitHubUrl(request.RequestUri?.ToString()))
        {
            return;
        }

        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN")
            ?? Environment.GetEnvironmentVariable("GH_TOKEN")
            ?? Environment.GetEnvironmentVariable("LEXORA_GITHUB_TOKEN");

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.Trim());
        }
    }

    /// <inheritdoc/>
    public UpdateInfo? LatestDiscoveredUpdate { get; private set; }

    /// <inheritdoc/>
    public Version GetCurrentVersion()
    {
        var asm = Assembly.GetEntryAssembly() ?? typeof(UpdateService).Assembly;
        return asm.GetName().Version ?? new Version(1, 0, 0, 0);
    }

    /// <inheritdoc/>
    public async Task<UpdateInfo?> CheckForUpdatesAsync(bool isManualCheck = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var curVersion = GetCurrentVersion();
            var curVerStr = $"{curVersion.Major}.{curVersion.Minor}.{curVersion.Build}";

            // 1. Query /releases/latest
            var requestUri = $"https://api.github.com/repos/{_repoOwner}/{_repoName}/releases/latest";
            using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
            request.Headers.UserAgent.ParseAdd("Lexora-Desktop-Client");
            request.Headers.Accept.ParseAdd("application/vnd.github.v3+json");
            AttachAuthHeader(request);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            JsonDocument? doc = null;

            if (response.IsSuccessStatusCode)
            {
                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                doc = JsonDocument.Parse(jsonContent);
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                // Fallback: If /releases/latest returns 404 (e.g. only pre-releases exist or GitHub indexing delay),
                // query /releases list and inspect the first non-draft release.
                _logger.LogInformation("'/releases/latest' returned 404, falling back to '/releases' list");
                var listUri = $"https://api.github.com/repos/{_repoOwner}/{_repoName}/releases";
                using var listRequest = new HttpRequestMessage(HttpMethod.Get, listUri);
                listRequest.Headers.UserAgent.ParseAdd("Lexora-Desktop-Client");
                listRequest.Headers.Accept.ParseAdd("application/vnd.github.v3+json");
                AttachAuthHeader(listRequest);

                using var listResponse = await _httpClient.SendAsync(listRequest, cancellationToken);
                if (listResponse.IsSuccessStatusCode)
                {
                    var listJson = await listResponse.Content.ReadAsStringAsync(cancellationToken);
                    using var listDoc = JsonDocument.Parse(listJson);
                    if (listDoc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var rel in listDoc.RootElement.EnumerateArray())
                        {
                            var isDraft = rel.TryGetProperty("draft", out var dProp) && dProp.GetBoolean();
                            if (!isDraft)
                            {
                                doc = JsonDocument.Parse(rel.GetRawText());
                                break;
                            }
                        }
                    }
                }
            }

            if (doc == null)
            {
                _logger.LogWarning("GitHub Releases check returned status code {StatusCode}", response.StatusCode);
                return null;
            }

            using (doc)
            {
                var root = doc.RootElement;
                var tagName = root.TryGetProperty("tag_name", out var tagProp) ? tagProp.GetString() ?? "" : "";
                var releaseTitle = root.TryGetProperty("name", out var nameProp) ? nameProp.GetString() ?? tagName : tagName;
                if (string.IsNullOrWhiteSpace(releaseTitle))
                {
                    releaseTitle = tagName;
                }
                var releaseNotes = root.TryGetProperty("body", out var bodyProp) ? bodyProp.GetString() ?? "" : "";
                var publishedAt = root.TryGetProperty("published_at", out var pubProp) && pubProp.TryGetDateTimeOffset(out var dt)
                    ? dt
                    : DateTimeOffset.UtcNow;

                string downloadUrl = string.Empty;
                string? assetApiUrl = null;
                long fileSize = 0;
                string? sha256Checksum = null;

                if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assetsProp.EnumerateArray())
                    {
                        var assetName = asset.TryGetProperty("name", out var anProp) ? anProp.GetString() ?? "" : "";
                        if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            var isSetup = assetName.Contains("Lexora-Setup", StringComparison.OrdinalIgnoreCase)
                                          || assetName.Contains("Setup", StringComparison.OrdinalIgnoreCase);

                            if (string.IsNullOrEmpty(downloadUrl) || isSetup)
                            {
                                downloadUrl = asset.TryGetProperty("browser_download_url", out var bdlProp) ? bdlProp.GetString() ?? "" : "";
                                assetApiUrl = asset.TryGetProperty("url", out var urlProp) ? urlProp.GetString() ?? null : null;
                                fileSize = asset.TryGetProperty("size", out var sProp) ? sProp.GetInt64() : 0;

                                // Parse native GitHub asset digest (e.g. "sha256:b794c417...")
                                if (string.IsNullOrEmpty(sha256Checksum) && asset.TryGetProperty("digest", out var digProp))
                                {
                                    var digStr = digProp.GetString() ?? "";
                                    var match = Regex.Match(digStr, @"[a-fA-F0-9]{64}");
                                    if (match.Success)
                                    {
                                        sha256Checksum = match.Value;
                                    }
                                }
                            }
                        }
                        else if (assetName.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase))
                        {
                            // In case a sha256 companion file is attached
                            var shaUrl = asset.TryGetProperty("browser_download_url", out var bdlProp) ? bdlProp.GetString() ?? "" : "";
                            if (!string.IsNullOrEmpty(shaUrl))
                            {
                                try
                                {
                                    using var shaReq = new HttpRequestMessage(HttpMethod.Get, shaUrl);
                                    shaReq.Headers.UserAgent.ParseAdd("Lexora-Desktop-Client");
                                    AttachAuthHeader(shaReq);
                                    using var shaResp = await _httpClient.SendAsync(shaReq, cancellationToken);
                                    if (shaResp.IsSuccessStatusCode)
                                    {
                                        var shaText = await shaResp.Content.ReadAsStringAsync(cancellationToken);
                                        var match = Regex.Match(shaText, @"[a-fA-F0-9]{64}");
                                        if (match.Success)
                                        {
                                            sha256Checksum = match.Value;
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogDebug(ex, "Failed to fetch companion .sha256 file from {Url}", shaUrl);
                                }
                            }
                        }
                    }
                }

                // If sha256 was not found in assets, check if it was specified in the release body
                if (string.IsNullOrEmpty(sha256Checksum))
                {
                    var bodyShaMatch = Regex.Match(releaseNotes, @"(?:SHA256|sha256)[\s:]+([a-fA-F0-9]{64})");
                    if (bodyShaMatch.Success)
                    {
                        sha256Checksum = bodyShaMatch.Groups[1].Value;
                    }
                }

                var info = new UpdateInfo(
                    CurrentVersion: curVerStr,
                    NewVersion: tagName,
                    ReleaseTitle: releaseTitle,
                    ReleaseNotes: releaseNotes,
                    DownloadUrl: downloadUrl,
                    FileSizeBytes: fileSize,
                    Sha256Checksum: sha256Checksum,
                    PublishedAt: publishedAt,
                    AssetApiUrl: assetApiUrl);

                LatestDiscoveredUpdate = info;
                return info;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for software updates from GitHub Releases");
            return null;
        }
    }

    /// <inheritdoc/>
    public async Task<string> DownloadUpdateAsync(UpdateInfo update, IProgress<UpdateDownloadProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (string.IsNullOrWhiteSpace(update.DownloadUrl))
        {
            throw new InvalidOperationException("Update asset download URL is missing.");
        }
        if (!IsTrustedGitHubUrl(update.DownloadUrl))
        {
            throw new SecurityException($"Untrusted or insecure update download URL blocked: '{update.DownloadUrl}'.");
        }

        const long maxUpdateDownloadBytes = 500L * 1024 * 1024; // 500 MB ceiling

        var baseTempDir = Path.Combine(Path.GetTempPath(), "Lexora", "updates");
        Directory.CreateDirectory(baseTempDir);

        // Sanitize version to prevent path traversal
        var safeVersion = Regex.Replace(update.NewVersion, @"[^a-zA-Z0-9_\.-]", "_");
        var fileName = $"Lexora-Setup-{safeVersion}.exe";
        var targetFilePath = Path.Combine(baseTempDir, fileName);

        // Verify canonical path to enforce Path Traversal Defense (AGENTS.md 6.1)
        var fullPath = SafePathHelper.ValidatePathWithinDirectory(targetFilePath, baseTempDir);

        _logger.LogInformation("Downloading software update {Version} to {Path} from {Url}", update.NewVersion, fullPath, update.DownloadUrl);

        HttpResponseMessage response;
        var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN")
            ?? Environment.GetEnvironmentVariable("GH_TOKEN")
            ?? Environment.GetEnvironmentVariable("LEXORA_GITHUB_TOKEN");

        // Primary download attempt
        var primaryReq = new HttpRequestMessage(HttpMethod.Get, update.DownloadUrl);
        primaryReq.Headers.UserAgent.ParseAdd("Lexora-Desktop-Client");

        response = await _httpClient.SendAsync(primaryReq, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        // If primary download failed with 404 (e.g. private repo) and AssetApiUrl + token are available, fallback to GitHub API asset download
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound
            && !string.IsNullOrWhiteSpace(update.AssetApiUrl)
            && IsTrustedGitHubUrl(update.AssetApiUrl)
            && !string.IsNullOrWhiteSpace(token))
        {
            response.Dispose();
            _logger.LogInformation("Primary download returned 404, attempting authenticated GitHub API asset download from {ApiUrl}", update.AssetApiUrl);
            var apiReq = new HttpRequestMessage(HttpMethod.Get, update.AssetApiUrl);
            apiReq.Headers.UserAgent.ParseAdd("Lexora-Desktop-Client");
            apiReq.Headers.Accept.ParseAdd("application/octet-stream");
            AttachAuthHeader(apiReq);

            response = await _httpClient.SendAsync(apiReq, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }

        using (response)
        {
            var finalRequestUri = response.RequestMessage?.RequestUri?.ToString();
            if (!string.IsNullOrWhiteSpace(finalRequestUri) && !IsTrustedGitHubUrl(finalRequestUri))
            {
                throw new SecurityException($"Redirect to untrusted update host blocked: '{finalRequestUri}'.");
            }

            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? update.FileSizeBytes;
            if (totalBytes > maxUpdateDownloadBytes)
            {
                throw new InvalidDataException($"Update package exceeds maximum allowed size ({maxUpdateDownloadBytes / (1024 * 1024)} MB).");
            }

            bool exceededSize = false;
            await using (var remoteStream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                long totalRead = 0;
                int bytesRead;

                while ((bytesRead = await remoteStream.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    totalRead += bytesRead;
                    if (totalRead > maxUpdateDownloadBytes)
                    {
                        exceededSize = true;
                        break;
                    }

                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);

                    var percent = totalBytes > 0 ? (double)totalRead / totalBytes * 100 : 0;
                    progress?.Report(new UpdateDownloadProgress(totalRead, totalBytes, percent));
                }
            }

            if (exceededSize)
            {
                try { File.Delete(fullPath); } catch { /* best effort cleanup */ }
                throw new InvalidDataException($"Update stream exceeded maximum allowed size ({maxUpdateDownloadBytes / (1024 * 1024)} MB).");
            }
        }

        // Mandatory cryptographic integrity verification
        if (string.IsNullOrWhiteSpace(update.Sha256Checksum))
        {
            try { File.Delete(fullPath); } catch { /* best effort cleanup */ }
            throw new InvalidDataException("Update package is missing a required SHA-256 checksum. File has been discarded.");
        }

        _logger.LogInformation("Verifying SHA-256 checksum for {File}", fullPath);
        await using (var verifyStream = File.OpenRead(fullPath))
        {
            var computedHashBytes = await SHA256.HashDataAsync(verifyStream, cancellationToken);
            var computedHashHex = Convert.ToHexString(computedHashBytes);

            if (!string.Equals(computedHashHex, update.Sha256Checksum, StringComparison.OrdinalIgnoreCase))
            {
                try { File.Delete(fullPath); } catch { /* best effort cleanup */ }
                throw new InvalidDataException($"SHA-256 checksum mismatch. Expected '{update.Sha256Checksum}', computed '{computedHashHex}'. File has been discarded.");
            }
        }

        _logger.LogInformation("SHA-256 verification passed for {File}", fullPath);

        return fullPath;
    }

    /// <inheritdoc/>
    public async Task LaunchInstallerAndExitAsync(string installerFilePath, bool silent = true)
    {
        if (string.IsNullOrWhiteSpace(installerFilePath))
        {
            throw new SecurityException("Installer executable path cannot be empty.");
        }

        var expectedUpdatesDir = Path.Combine(Path.GetTempPath(), "Lexora", "updates");
        string validatedInstallerPath;
        try
        {
            validatedInstallerPath = SafePathHelper.ValidatePathWithinDirectory(installerFilePath, expectedUpdatesDir);
        }
        catch (Exception ex) when (ex is not SecurityException)
        {
            throw new SecurityException($"Installer path is outside the trusted updates directory: '{installerFilePath}'.", ex);
        }

        if (!string.Equals(Path.GetExtension(validatedInstallerPath), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            throw new SecurityException($"Blocked launching non-executable update file: '{validatedInstallerPath}'.");
        }

        if (!File.Exists(validatedInstallerPath))
        {
            throw new FileNotFoundException("Installer executable was not found.", validatedInstallerPath);
        }

        _logger.LogInformation("Initiating pre-update database snapshot and application exit for {Installer}", validatedInstallerPath);

        // Step 1: Pre-update database backup snapshot
        try
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var backupDir = Path.Combine(appData, "Lexora", "backups", "pre-update");
            Directory.CreateDirectory(backupDir);
            await _backupService.CreateBackupAsync(backupDir);
            _logger.LogInformation("Pre-update database snapshot created successfully in {Dir}", backupDir);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Pre-update database backup encountered an error, continuing update invocation.");
        }

        // Step 2: Clear SQLite connection pools so no database files are locked during overwrite
        try
        {
            SqliteConnection.ClearAllPools();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Error clearing SQLite connection pools");
        }

        // Step 3: Launch Inno Setup installer
        // /CLOSEAPPLICATIONS instructs Inno Setup to cleanly close running instances of Lexora
        // /RESTARTAPPLICATIONS re-launches the application after upgrade
        // /SILENT executes with a minimal progress dialog without blocking Next prompts
        var arguments = silent
            ? "/SILENT /SP- /NORESTART /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS"
            : "/CLOSEAPPLICATIONS /RESTARTAPPLICATIONS";

        var startInfo = new ProcessStartInfo
        {
            FileName = validatedInstallerPath,
            Arguments = arguments,
            UseShellExecute = true
        };

        Process.Start(startInfo);

        // Step 4: Gracefully terminate current process
        await Task.Delay(250);
        Environment.Exit(0);
    }
}
