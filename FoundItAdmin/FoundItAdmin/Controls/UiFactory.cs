using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Controls;

/// <summary>Produces consistently-styled controls throughout the app.</summary>
public static class UiFactory
{
    // ── Buttons ───────────────────────────────────────────────────────────────

    public static Button PrimaryButton(string text, int width = 140, int height = 36)
    {
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.Orange,
            ForeColor = Color.White,
            Font = AppTheme.FontBtn,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = AppTheme.OrangeHov;
        return btn;
    }

    public static Button SecondaryButton(string text, int width = 140, int height = 36)
    {
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.White,
            ForeColor = AppTheme.Navy,
            Font = AppTheme.FontBtn,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        btn.FlatAppearance.BorderColor = AppTheme.Navy;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.MouseOverBackColor = AppTheme.Cream;
        return btn;
    }

    public static Button DangerButton(string text, int width = 140, int height = 36)
    {
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = AppTheme.StatusRejected,
            ForeColor = Color.White,
            Font = AppTheme.FontBtn,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#dc2626");
        return btn;
    }

    // ── Labels ────────────────────────────────────────────────────────────────

    public static Label Heading2(string text)
        => new() { Text = text, Font = AppTheme.FontH2, ForeColor = AppTheme.TextDark, AutoSize = true };

    public static Label Heading3(string text)
        => new() { Text = text, Font = AppTheme.FontH3, ForeColor = AppTheme.TextDark, AutoSize = true };

    public static Label BodyLabel(string text, Color? color = null)
        => new() { Text = text, Font = AppTheme.FontBody, ForeColor = color ?? AppTheme.TextDark, AutoSize = true };

    public static Label MutedLabel(string text)
        => new() { Text = text, Font = AppTheme.FontSmall, ForeColor = AppTheme.TextMuted, AutoSize = true };

    // ── Status badge ──────────────────────────────────────────────────────────

    public static Panel StatusBadge(string status)
    {
        var label = new Label
        {
            Text = AppTheme.StatusLabel(status),
            Font = AppTheme.FontBadge,
            ForeColor = AppTheme.StatusColor(status),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
        };

        var panel = new Panel
        {
            BackColor = AppTheme.StatusBackground(status),
            Padding = new Padding(8, 3, 8, 3),
            Height = 24,
        };

        label.Dock = DockStyle.Fill;
        panel.Controls.Add(label);
        panel.Width = TextRenderer.MeasureText(label.Text, label.Font).Width + 20;
        return panel;
    }

    // ── Card panel ────────────────────────────────────────────────────────────

    public static Panel Card(int? width = null, int? height = null)
    {
        var p = new Panel
        {
            BackColor = Color.White,
            Padding = new Padding(16),
        };
        if (width.HasValue)  p.Width = width.Value;
        if (height.HasValue) p.Height = height.Value;
        p.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        return p;
    }

    // ── Separator ─────────────────────────────────────────────────────────────

    public static Panel HSeparator(int? width = null)
        => new()
        {
            Height = 1,
            BackColor = AppTheme.Border,
            Width = width ?? 100,
            Dock = width.HasValue ? DockStyle.None : DockStyle.Top,
        };

    // ── TextBox ───────────────────────────────────────────────────────────────

    public static TextBox StyledTextBox(bool multiline = false, int height = 28)
    {
        var tb = new TextBox
        {
            Font = AppTheme.FontBody,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            ForeColor = AppTheme.TextDark,
            Height = multiline ? height : 28,
            Multiline = multiline,
        };
        return tb;
    }

    // ── ComboBox ──────────────────────────────────────────────────────────────

    public static ComboBox StyledComboBox(int width = 150)
    {
        return new ComboBox
        {
            Font = AppTheme.FontBody,
            FlatStyle = FlatStyle.Flat,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = width,
            BackColor = Color.White,
        };
    }

    // ── Loading spinner label ─────────────────────────────────────────────────

    public static Label LoadingLabel(string text = "Chargement…")
        => new()
        {
            Text = text,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.TextMuted,
            AutoSize = true,
        };
}
