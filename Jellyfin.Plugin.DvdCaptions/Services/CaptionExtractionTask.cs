using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.DvdCaptions.Services;

/// <summary>
/// Scheduled task that scans the library for videos with embedded CEA-608/708 captions
/// and extracts them to SRT files.
/// </summary>
public partial class CaptionExtractionTask : IScheduledTask
{
    private readonly ILibraryManager _libraryManager;
    private readonly CaptionExtractionService _extractionService;
    private readonly ILogger<CaptionExtractionTask> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CaptionExtractionTask"/> class.
    /// </summary>
    /// <param name="libraryManager">Jellyfin library manager.</param>
    /// <param name="extractionService">Caption extraction service.</param>
    /// <param name="logger">Logger instance.</param>
    public CaptionExtractionTask(
        ILibraryManager libraryManager,
        CaptionExtractionService extractionService,
        ILogger<CaptionExtractionTask> logger)
    {
        _libraryManager = libraryManager;
        _extractionService = extractionService;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "Extract DVD Captions";

    /// <inheritdoc />
    public string Key => "DvdCaptionsExtraction";

    /// <inheritdoc />
    public string Description => "Scans video files for embedded CEA-608/708 closed captions and extracts them to SRT files.";

    /// <inheritdoc />
    public string Category => "DVD Captions";

    /// <inheritdoc />
    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration;
        if (config is null || !config.EnableAutomaticExtraction)
        {
            _logger.LogInformation("DVD Captions extraction is disabled, skipping");
            return;
        }

        var query = new InternalItemsQuery
        {
            MediaTypes = [MediaType.Video],
            IsVirtualItem = false,
            Recursive = true
        };

        var items = _libraryManager.GetItemList(query);
        var videoItems = items
            .Where(i => !string.IsNullOrEmpty(i.Path))
            .ToList();

        LogScanningItems(_logger, videoItems.Count);

        var processed = 0;
        var extracted = 0;

        foreach (var item in videoItems)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (CaptionExtractionService.HasExistingSrtFiles(item.Path))
            {
                LogSkippingExisting(_logger, item.Path);
                processed++;
                progress.Report((double)processed / videoItems.Count * 100);
                continue;
            }

            var success = await _extractionService.ExtractCaptionsAsync(item.Path, cancellationToken)
                .ConfigureAwait(false);

            if (success)
            {
                extracted++;
            }

            processed++;
            progress.Report((double)processed / videoItems.Count * 100);
        }

        LogScanComplete(_logger, extracted, videoItems.Count);
    }

    /// <inheritdoc />
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        return
        [
            new TaskTriggerInfo
            {
                Type = TaskTriggerInfoType.StartupTrigger
            }
        ];
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "DVD Captions: scanning {Count} video items")]
    private static partial void LogScanningItems(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Skipping {Path}: SRT files already exist")]
    private static partial void LogSkippingExisting(ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "DVD Captions extraction complete: {Extracted} files extracted out of {Total} scanned")]
    private static partial void LogScanComplete(ILogger logger, int extracted, int total);
}
