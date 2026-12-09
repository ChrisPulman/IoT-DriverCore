// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using IoT.Driver.S7PlcRx.Simulator;
using IoT.Driver.S7PlcRx.Simulator.Import;
using Microsoft.Win32;

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>Imports WinCC tags into the local configuration editor.</summary>
public partial class MainWindow
{
    /// <summary>Reads the workbook without writing to it.</summary>
    /// <param name="path">The selected workbook path.</param>
    /// <returns>The parsed symbolic tag definitions.</returns>
    private static WinCcImportResult ReadWinCcWorkbook(string path)
    {
        using var workbook = File.OpenRead(path);
        return WinCcTagImporter.Read(workbook);
    }

    /// <summary>Uses the canonical key for a draft path and retains incomplete edits as written.</summary>
    /// <param name="path">The draft symbolic path.</param>
    /// <returns>The key used to compare draft and imported paths.</returns>
    private static string DraftPathKey(string path)
    {
        try
        {
            return WinCcTagImporter.GetPathKey(path);
        }
        catch (ArgumentException)
        {
            return path;
        }
    }

    /// <summary>Merges tag definitions and compatible ADS mappings into the draft.</summary>
    /// <param name="rows">The current editor rows.</param>
    /// <param name="tags">The imported definitions.</param>
    /// <returns>The count of existing tags and newly added mappings.</returns>
    private static (int Existing, int Mapped) MergeWinCcTags(ObservableCollection<TagRow> rows, SimulatorTag[] tags)
    {
        var paths = new Dictionary<string, TagRow>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            _ = paths.TryAdd(DraftPathKey(row.Path), row);
        }

        var existing = 0;
        var mapped = 0;
        foreach (var tag in tags)
        {
            var path = WinCcTagImporter.GetPathKey(tag.Path);
            if (paths.TryGetValue(path, out var row))
            {
                existing++;
                if (string.IsNullOrEmpty(row.AdsSymbol) && tag.AdsSymbol is not null && string.Equals(row.DataType, tag.DataType, StringComparison.OrdinalIgnoreCase))
                {
                    row.AdsSymbol = tag.AdsSymbol;
                    mapped++;
                }

                continue;
            }

            var added = new TagRow { Path = tag.Path, DataType = tag.DataType, Value = tag.Value, StringLength = tag.StringLength, AdsSymbol = tag.AdsSymbol };
            paths.Add(path, added);
            rows.Add(added);
            if (tag.AdsSymbol is not null)
            {
                mapped++;
            }
        }

        return (existing, mapped);
    }

    /// <summary>Finds the most common repeated namespace and structure prefix in the workbook.</summary>
    /// <param name="tags">The imported tag definitions.</param>
    /// <returns>A candidate for the editable ADS subscription selection.</returns>
    private static string? SuggestSubscriptionRoot(SimulatorTag[] tags)
    {
        var structures = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var tag in tags)
        {
            if (tag.AdsSymbol is not { } path)
            {
                continue;
            }

            var first = path.IndexOf('.');
            var second = path.IndexOf('.', first + 1);
            if (first > 0 && second > first + 1)
            {
                var root = path[..second];
                structures[root] = structures.GetValueOrDefault(root) + 1;
            }
        }

        var repeated = structures.Count > 0 ? structures.MaxBy(static root => root.Value) : default;
        return repeated.Value > 1 ? repeated.Key : null;
    }

    /// <summary>Reads a selected WinCC workbook and stages its tags for review.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void ImportWinCc_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Import WinCC tag list", Filter = "Excel workbook (*.xlsx)|*.xlsx" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        await RunAsync(async () =>
        {
            Commit(Tags);
            var path = dialog.FileName;
            var imported = await Task.Run(() => ReadWinCcWorkbook(path));
            StageWinCcTags(imported);
        });
    }

    /// <summary>Merges imported tags while preserving existing edits.</summary>
    /// <param name="imported">The parsed definitions and row diagnostics.</param>
    private void StageWinCcTags(WinCcImportResult imported)
    {
        var rows = (ObservableCollection<TagRow>)Tags.ItemsSource;
        var (existing, mapped) = MergeWinCcTags(rows, imported.Tags);
        if (string.IsNullOrWhiteSpace(AdsSubscriptionRoot.Text) && SuggestSubscriptionRoot(imported.Tags) is { } root)
        {
            AdsSubscriptionRoot.Text = root;
        }

        ImportWarnings.Visibility = imported.Issues.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        var details = new StringBuilder();
        foreach (var issue in imported.Issues)
        {
            _ = details.AppendLine(CultureInfo.InvariantCulture, $"Row {issue.Row}: {issue.Message}");
        }

        ImportIssueDetails.Text = details.ToString();
        Feedback.Text = $"Staged {imported.Tags.Length - existing} WinCC tags and added {mapped} ADS mappings. Kept {existing} existing tags and skipped "
            + $"{imported.HmiOnlyCount} HMI-only rows, {imported.DuplicateCount} duplicate rows, and {imported.Issues.Length} rows with issues.";
    }

    /// <summary>Reads the parent structure from either a path or a member wildcard.</summary>
    /// <returns>The ADS symbol to subscribe to.</returns>
    private string ReadSubscriptionRoot()
    {
        const string memberWildcard = ".*";
        var root = AdsSubscriptionRoot.Text.Trim();
        return root.EndsWith(memberWildcard, StringComparison.Ordinal) ? root[..^memberWildcard.Length] : root;
    }
}
