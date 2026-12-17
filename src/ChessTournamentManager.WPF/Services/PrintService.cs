using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.WPF.ViewModels;

namespace ChessTournamentManager.WPF.Services;

/// <summary>
/// Prints the pairings of a round and the standings, to post them on the wall of the
/// playing hall. A WPF FlowDocument is built and sent to the Windows print dialog; choose
/// "Microsoft Print to PDF" there to create a PDF file instead.
/// </summary>
public static class PrintService
{
    private static readonly Brush HeaderBackground = new SolidColorBrush(Color.FromRgb(0xE8, 0xEE, 0xF4));
    private static readonly Brush LineBrush = new SolidColorBrush(Color.FromRgb(0xC8, 0xD0, 0xDA));

    public static void PrintPairings(Tournament tournament, Round round)
    {
        Dictionary<int, decimal> pointsBefore = RoundHelpers.PointsBefore(tournament, round.Number);
        var rows = round.Matches.Select(m => new MatchRowViewModel(m, tournament, pointsBefore)).Select(r => new[]
        {
            r.BoardNumber.ToString(), r.WhiteText, r.WhiteRating, r.WhitePoints, r.ResultText,
            r.BlackPoints, r.BlackText, r.BlackRating
        });

        FlowDocument document = CreateDocument(tournament, $"Pairings – Round {round.Number} of {tournament.NumberOfRounds}");
        document.Blocks.Add(CreateTable(
            new[] { "Bo.", "White", "Rtg", "Pts", "Result", "Pts", "Black", "Rtg" },
            new[] { 0.5, 3.0, 0.8, 0.6, 1.0, 0.6, 3.0, 0.8 },
            rows));

        Print(document, $"{tournament.Name} – Round {round.Number} pairings");
    }

    public static void PrintStandings(Tournament tournament, IReadOnlyList<StandingEntry> standings, string subtitle)
    {
        var rows = standings.Select(s => new[]
        {
            s.RankText,
            s.Player.FullName + (s.Player.IsWithdrawn ? " (withdrawn)" : string.Empty) + (s.DecidedByArbiter ? " *" : string.Empty),
            s.Player.FideId?.ToString() ?? string.Empty,
            RoundHelpers.FormatRating(s.Player.Rating),
            RoundHelpers.FormatPoints(s.Points),
            s.BuchholzCut1.ToString("0.#"),
            s.Buchholz.ToString("0.#"),
            s.SonnebornBerger.ToString("0.##"),
            s.DirectEncounterText,
            s.Wins.ToString()
        });

        FlowDocument document = CreateDocument(tournament, $"Standings – {subtitle}");
        document.Blocks.Add(CreateTable(
            new[] { "Rk.", "Name", "FIDE ID", "Rtg", "Pts", "TB1", "TB2", "TB3", "TB4", "TB5" },
            new[] { 0.6, 3.2, 1.2, 0.8, 0.6, 0.6, 0.6, 0.7, 0.6, 0.6 },
            rows));

        document.Blocks.Add(new Paragraph(new Run(
            "TB1 Buchholz Cut-1 · TB2 Buchholz · TB3 Sonneborn-Berger · TB4 Direct encounter · TB5 Games won" +
            (standings.Any(s => s.DecidedByArbiter) ? "\n* First place decided by the arbiter (play-off or drawing of lots)." : string.Empty)))
        {
            FontSize = 9,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 10, 0, 0)
        });

        Print(document, $"{tournament.Name} – standings");
    }

    private static FlowDocument CreateDocument(Tournament tournament, string title)
    {
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 11,
            PagePadding = new Thickness(48),
            ColumnGap = 0
        };

        string place = string.IsNullOrEmpty(tournament.Location) ? string.Empty : $"{tournament.Location} · ";
        document.Blocks.Add(new Paragraph(new Run(tournament.Name)) { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0) });
        document.Blocks.Add(new Paragraph(new Run($"{place}{tournament.StartDate:d MMMM yyyy} · Swiss system"))
        {
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 2, 0, 10)
        });
        document.Blocks.Add(new Paragraph(new Run(title)) { FontSize = 14, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        return document;
    }

    private static Table CreateTable(string[] headers, double[] widths, IEnumerable<string[]> rows)
    {
        var table = new Table { CellSpacing = 0, BorderBrush = LineBrush, BorderThickness = new Thickness(0.5) };
        foreach (double width in widths)
        {
            table.Columns.Add(new TableColumn { Width = new GridLength(width, GridUnitType.Star) });
        }

        var group = new TableRowGroup();
        table.RowGroups.Add(group);

        var header = new TableRow { Background = HeaderBackground, FontWeight = FontWeights.SemiBold };
        foreach (string text in headers)
        {
            header.Cells.Add(CreateCell(text));
        }

        group.Rows.Add(header);

        foreach (string[] values in rows)
        {
            var row = new TableRow();
            foreach (string text in values)
            {
                row.Cells.Add(CreateCell(text));
            }

            group.Rows.Add(row);
        }

        return table;
    }

    private static TableCell CreateCell(string text) => new(new Paragraph(new Run(text)) { Margin = new Thickness(0) })
    {
        Padding = new Thickness(5, 3, 5, 3),
        BorderBrush = LineBrush,
        BorderThickness = new Thickness(0, 0, 0.5, 0.5)
    };

    private static void Print(FlowDocument document, string description)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        document.PageWidth = dialog.PrintableAreaWidth;
        document.PageHeight = dialog.PrintableAreaHeight;
        document.ColumnWidth = dialog.PrintableAreaWidth; // one column over the whole page
        dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, description);
    }
}
