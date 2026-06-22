using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using FoundItAdmin.Api;
using FoundItAdmin.Controls;
using FoundItAdmin.Forms;
using FoundItAdmin.Models;
using FoundItAdmin.Theme;

namespace FoundItAdmin.Views;

public class ItemsListView : UserControl
{
    private readonly MainShellForm _shell;

    // Toolbar
    private TextBox _searchBox = null!;
    private ComboBox _statusCombo = null!;
    private ComboBox _sortCombo = null!;
    private Button _searchBtn = null!;

    // Table
    private DataGridView _grid = null!;
    private Label _loading = null!;
    private Label _error = null!;

    // Pagination
    private Label _pageLabel = null!;
    private Button _prevBtn = null!;
    private Button _nextBtn = null!;

    // State
    private int _currentPage = 1;
    private int _lastPage = 1;

    public ItemsListView(MainShellForm shell)
    {
        _shell = shell;
        BackColor = AppTheme.Cream;
        Padding = new Padding(0);
        InitializeComponent();
        _ = LoadItemsAsync();
    }

    private void InitializeComponent()
    {
        // ── Toolbar ────────────────────────────────────────────────────────────
        var toolbar = new Panel
        {
            Height = 60,
            Dock = DockStyle.Top,
            BackColor = Color.White,
            Padding = new Padding(20, 12, 20, 8),
        };
        toolbar.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
        };

        _searchBox = UiFactory.StyledTextBox();
        _searchBox.Width = 240;
        _searchBox.Location = new Point(20, 16);
        _searchBox.PlaceholderText = "Rechercher un objet…";
        _searchBox.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) ResetAndLoad(); };
        toolbar.Controls.Add(_searchBox);

        _statusCombo = UiFactory.StyledComboBox(140);
        _statusCombo.Location = new Point(_searchBox.Right + 12, 16);
        _statusCombo.Items.AddRange(new object[] { "Tous les statuts", "Disponible", "Réclamé", "Restitué" });
        _statusCombo.SelectedIndex = 0;
        _statusCombo.SelectedIndexChanged += (s, e) => ResetAndLoad();
        toolbar.Controls.Add(_statusCombo);

        _sortCombo = UiFactory.StyledComboBox(130);
        _sortCombo.Location = new Point(_statusCombo.Right + 12, 16);
        _sortCombo.Items.AddRange(new object[] { "Plus récent", "Plus ancien" });
        _sortCombo.SelectedIndex = 0;
        _sortCombo.SelectedIndexChanged += (s, e) => ResetAndLoad();
        toolbar.Controls.Add(_sortCombo);

        _searchBtn = UiFactory.PrimaryButton("Rechercher", 100, 28);
        _searchBtn.Location = new Point(_sortCombo.Right + 12, 16);
        _searchBtn.Click += (s, e) => ResetAndLoad();
        toolbar.Controls.Add(_searchBtn);

        // ── Grid ───────────────────────────────────────────────────────────────
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = AppTheme.Cream,
            BorderStyle = BorderStyle.None,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = AppTheme.FontBody,
            GridColor = AppTheme.Border,
            ColumnHeadersHeight = 36,
            RowTemplate = { Height = 44 },
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        };
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Navy,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0),
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.White,
            ForeColor = AppTheme.TextDark,
            SelectionBackColor = ColorTranslator.FromHtml("#e8f0fe"),
            SelectionForeColor = AppTheme.TextDark,
            Padding = new Padding(8, 0, 0, 0),
        };
        _grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Cream,
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colId", HeaderText = "ID", FillWeight = 5 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Nom de l'objet", FillWeight = 28 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCategory", HeaderText = "Catégorie", FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colLocation", HeaderText = "Lieu", FillWeight = 16 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colDate", HeaderText = "Trouvé le", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = "Statut", FillWeight = 12 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPostedAt", HeaderText = "Publié le", FillWeight = 13 });

        _grid.CellFormatting += OnCellFormatting;

        // ── Footer (pagination) ────────────────────────────────────────────────
        var footer = new Panel
        {
            Height = 48,
            Dock = DockStyle.Bottom,
            BackColor = Color.White,
            Padding = new Padding(16, 10, 16, 8),
        };
        footer.Paint += (s, e) =>
        {
            using var pen = new Pen(AppTheme.Border, 1);
            e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
        };

        _prevBtn = UiFactory.SecondaryButton("◀ Précédent", 110, 28);
        _prevBtn.Location = new Point(16, 10);
        _prevBtn.Click += (s, e) => { _currentPage--; _ = LoadItemsAsync(); };
        footer.Controls.Add(_prevBtn);

        _pageLabel = UiFactory.BodyLabel("Page 1 / 1");
        footer.Controls.Add(_pageLabel);

        _nextBtn = UiFactory.SecondaryButton("Suivant ▶", 110, 28);
        _nextBtn.Click += (s, e) => { _currentPage++; _ = LoadItemsAsync(); };
        footer.Controls.Add(_nextBtn);

        footer.Layout += (s, e) =>
        {
            _pageLabel.Top = (footer.Height - _pageLabel.Height) / 2;
            _pageLabel.Left = (footer.Width - _pageLabel.Width) / 2;
            _nextBtn.Left = footer.Width - _nextBtn.Width - 16;
            _nextBtn.Top = 10;
        };

        // ── Loading / error overlays ───────────────────────────────────────────
        _loading = UiFactory.LoadingLabel("Chargement des objets…");
        _error = new Label
        {
            ForeColor = AppTheme.StatusRejected,
            Font = AppTheme.FontBody,
            AutoSize = true,
            Visible = false,
        };

        var center = new Panel { Dock = DockStyle.Fill };
        center.Controls.Add(_grid);
        center.Controls.Add(_loading);
        center.Controls.Add(_error);
        center.Layout += (s, e) =>
        {
            _loading.Location = new Point((center.Width - _loading.Width) / 2, (center.Height - _loading.Height) / 2);
            _error.Location = new Point((center.Width - _error.Width) / 2, (center.Height - _error.Height) / 2);
        };

        Controls.Add(center);
        Controls.Add(footer);
        Controls.Add(toolbar);
    }

    private void ResetAndLoad()
    {
        _currentPage = 1;
        _ = LoadItemsAsync();
    }

    private async Task LoadItemsAsync()
    {
        SetLoading(true);
        try
        {
            string? status = _statusCombo.SelectedIndex switch
            {
                1 => "available",
                2 => "claimed",
                3 => "returned",
                _ => null,
            };
            string sort = _sortCombo.SelectedIndex == 1 ? "oldest" : "newest";
            string search = _searchBox.Text.Trim();

            var data = await AppState.Api.GetItemsAsync(search, status, sort, _currentPage);

            // ── FIX: removed debug MessageBox.Show that was popping on every load ──

            _grid.Rows.Clear();
            foreach (var item in data.Data)
            {
                _grid.Rows.Add(
                    $"#{item.Id}",
                    item.Name,
                    item.Category ?? "—",
                    item.Location ?? "—",
                    item.FoundDate ?? "—",
                    AppTheme.StatusLabel(item.Status),
                    item.CreatedAt.HasValue
                        ? item.CreatedAt.Value.ToString("dd/MM/yyyy")
                        : "—"
                );
                _grid.Rows[_grid.Rows.Count - 1].Tag = item;
            }

            _lastPage = data.Meta?.LastPage ?? 1;
            _pageLabel.Text = $"Page {_currentPage} / {_lastPage}  ({data.Meta?.Total ?? 0} total)";
            _prevBtn.Enabled = _currentPage > 1;
            _nextBtn.Enabled = _currentPage < _lastPage;

            _error.Visible = false;
        }
        catch (ApiException ex)
        {
            ShowError(ex.StatusCode == 401
                ? "Session expirée. Veuillez vous reconnecter."
                : ex.GetUserMessage());
        }
        catch (Exception ex)
        {
            ShowError($"Impossible de charger les objets : {ex.Message}");
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void SetLoading(bool on)
    {
        _loading.Visible = on;
        _grid.Visible = !on;
    }

    private void ShowError(string msg)
    {
        _error.Text = msg;
        _error.Visible = true;
    }

    private void OnCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
        if (_grid.Rows[e.RowIndex].Tag is not ItemDto item) return;

        if (_grid.Columns[e.ColumnIndex]?.Name == "colStatus")
        {
            e.CellStyle.ForeColor = AppTheme.StatusColor(item.Status);
            e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            e.FormattingApplied = true;
        }
    }
}
