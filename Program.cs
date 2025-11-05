using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace ControleEntradaBombas
{
    public class PumpRecord
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Serial { get; set; }
        public string Tipo { get; set; }
        public string Tamanho { get; set; } // Pequena, Média, Grande
        public decimal PotenciaCV { get; set; }
        public string AvaliacaoInicial { get; set; }
        public string Prioridade { get; set; }
        public DateTime DataEntrada { get; set; } = DateTime.Now;
    }

    public static class DataStore
    {
        private static readonly string AppFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UniaoEletromecanica");
        private static readonly string FilePath = Path.Combine(AppFolder, "records.json");
        private static List<PumpRecord> cache = null;

        public static List<PumpRecord> Load()
        {
            if (cache != null) return cache;
            try
            {
                if (!Directory.Exists(AppFolder)) Directory.CreateDirectory(AppFolder);
                if (!File.Exists(FilePath))
                {
                    cache = new List<PumpRecord>();
                    Save();
                }
                else
                {
                    var json = File.ReadAllText(FilePath);
                    cache = JsonSerializer.Deserialize<List<PumpRecord>>(json) ?? new List<PumpRecord>();
                }
            }
            catch
            {
                cache = new List<PumpRecord>();
            }
            return cache;
        }

        public static void Save()
        {
            if (cache == null) cache = new List<PumpRecord>();
            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(cache, options));
        }

        public static void Add(PumpRecord r)
        {
            Load();
            cache.Add(r);
            Save();
        }

        public static void Update(PumpRecord r)
        {
            Load();
            var idx = cache.FindIndex(x => x.Id == r.Id);
            if (idx >= 0) cache[idx] = r;
            Save();
        }

        public static void Remove(Guid id)
        {
            Load();
            cache.RemoveAll(x => x.Id == id);
            Save();
        }
    }

    public class MainForm : Form
    {
        private DataGridView dgv;
        private TextBox txtSerial, txtTipo, txtPotencia, txtAvaliacao, txtPesquisa;
        private ComboBox cbTamanho;
        private Button btnNovo, btnSalvar, btnExcluir, btnExportCsv, btnPriorizar;
        private BindingSource bs = new BindingSource();

        public MainForm()
        {
            Text = "Controle de Entrada - União Eletromecânica";
            Width = 1000;
            Height = 640;
            StartPosition = FormStartPosition.CenterScreen;

            InitializeComponents();
            LoadDataGrid();
        }

        private void InitializeComponents()
        {
            dgv = new DataGridView { Left = 10, Top = 200, Width = 960, Height = 380, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Serial", HeaderText = "Número de Série", Width = 160 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tipo", HeaderText = "Tipo", Width = 160 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tamanho", HeaderText = "Tamanho", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PotenciaCV", HeaderText = "Potência (CV)", Width = 110 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "AvaliacaoInicial", HeaderText = "Avaliação Inicial", Width = 230 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Prioridade", HeaderText = "Prioridade", Width = 110 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DataEntrada", HeaderText = "Data Entrada", Width = 140 });
            dgv.CellDoubleClick += Dgv_CellDoubleClick;

            var lblSerial = new Label { Left = 10, Top = 10, Text = "Número de Série:" };
            txtSerial = new TextBox { Left = 120, Top = 8, Width = 220 };

            var lblTipo = new Label { Left = 360, Top = 10, Text = "Tipo:" };
            txtTipo = new TextBox { Left = 410, Top = 8, Width = 220 };

            var lblTamanho = new Label { Left = 10, Top = 44, Text = "Tamanho:" };
            cbTamanho = new ComboBox { Left = 120, Top = 40, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cbTamanho.Items.AddRange(new[] { "Pequena", "Média", "Grande" });
            cbTamanho.SelectedIndex = 0;

            var lblPotencia = new Label { Left = 300, Top = 44, Text = "Potência (CV):" };
            txtPotencia = new TextBox { Left = 400, Top = 40, Width = 120 };

            var lblAvaliacao = new Label { Left = 10, Top = 78, Text = "Avaliação Inicial:" };
            txtAvaliacao = new TextBox { Left = 120, Top = 76, Width = 510, Height = 80, Multiline = true };

            btnNovo = new Button { Left = 650, Top = 8, Width = 120, Text = "Novo" };
            btnSalvar = new Button { Left = 650, Top = 44, Width = 120, Text = "Salvar" };
            btnExcluir = new Button { Left = 780, Top = 8, Width = 120, Text = "Excluir" };
            btnExportCsv = new Button { Left = 780, Top = 44, Width = 120, Text = "Exportar CSV" };
            btnPriorizar = new Button { Left = 650, Top = 120, Width = 250, Text = "Ajustar Prioridade Automática" };

            btnNovo.Click += BtnNovo_Click;
            btnSalvar.Click += BtnSalvar_Click;
            btnExcluir.Click += BtnExcluir_Click;
            btnExportCsv.Click += BtnExportCsv_Click;
            btnPriorizar.Click += BtnPriorizar_Click;

            var lblPesquisa = new Label { Left = 10, Top = 160, Text = "Pesquisar (Nº Série):" };
            txtPesquisa = new TextBox { Left = 150, Top = 156, Width = 300 };
            var btnPesquisa = new Button { Left = 470, Top = 154, Width = 100, Text = "Pesquisar" };
            var btnLimparPesquisa = new Button { Left = 580, Top = 154, Width = 100, Text = "Limpar" };
            btnPesquisa.Click += BtnPesquisa_Click;
            btnLimparPesquisa.Click += BtnLimparPesquisa_Click;

            Controls.AddRange(new Control[] { dgv, lblSerial, txtSerial, lblTipo, txtTipo, lblTamanho, cbTamanho, lblPotencia, txtPotencia, lblAvaliacao, txtAvaliacao,
                btnNovo, btnSalvar, btnExcluir, btnExportCsv, btnPriorizar, lblPesquisa, txtPesquisa, btnPesquisa, btnLimparPesquisa});
        }

        private void LoadDataGrid()
        {
            var list = DataStore.Load();
            bs.DataSource = list.OrderByDescending(x => x.DataEntrada).ToList();
            dgv.DataSource = bs;
        }

        private void BtnNovo_Click(object sender, EventArgs e)
        {
            ClearForm();
        }

        private void ClearForm()
        {
            txtSerial.Text = "";
            txtTipo.Text = "";
            cbTamanho.SelectedIndex = 0;
            txtPotencia.Text = "";
            txtAvaliacao.Text = "";
            dgv.ClearSelection();
        }

        private void BtnSalvar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSerial.Text)) { MessageBox.Show("O número de série é obrigatório."); return; }
            if (!decimal.TryParse(txtPotencia.Text, out decimal potencia)) { MessageBox.Show("Potência inválida."); return; }

            PumpRecord selected = null;
            if (dgv.SelectedRows.Count > 0)
            {
                selected = dgv.SelectedRows[0].DataBoundItem as PumpRecord;
            }

            if (selected == null)
            {
                var r = new PumpRecord
                {
                    Serial = txtSerial.Text.Trim(),
                    Tipo = txtTipo.Text.Trim(),
                    Tamanho = cbTamanho.SelectedItem.ToString(),
                    PotenciaCV = potencia,
                    AvaliacaoInicial = txtAvaliacao.Text.Trim(),
                    Prioridade = CalcularPrioridade(cbTamanho.SelectedItem.ToString(), potencia, txtAvaliacao.Text.Trim()),
                    DataEntrada = DateTime.Now
                };
                DataStore.Add(r);
            }
            else
            {
                selected.Serial = txtSerial.Text.Trim();
                selected.Tipo = txtTipo.Text.Trim();
                selected.Tamanho = cbTamanho.SelectedItem.ToString();
                selected.PotenciaCV = potencia;
                selected.AvaliacaoInicial = txtAvaliacao.Text.Trim();
                selected.Prioridade = CalcularPrioridade(selected.Tamanho, potencia, selected.AvaliacaoInicial);
                DataStore.Update(selected);
            }

            LoadDataGrid();
            ClearForm();
        }

        private void BtnExcluir_Click(object sender, EventArgs e)
        {
            if (dgv.SelectedRows.Count == 0) { MessageBox.Show("Selecione um registro para excluir."); return; }
            var selected = dgv.SelectedRows[0].DataBoundItem as PumpRecord;
            if (selected == null) return;
            var res = MessageBox.Show($"Excluir registro {selected.Serial}?", "Confirmar", MessageBoxButtons.YesNo);
            if (res == DialogResult.Yes)
            {
                DataStore.Remove(selected.Id);
                LoadDataGrid();
                ClearForm();
            }
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            var list = DataStore.Load();
            if (!list.Any()) { MessageBox.Show("Nenhum registro para exportar."); return; }
            using (var sfd = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "controle_bombas.csv" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    using (var sw = new StreamWriter(sfd.FileName))
                    {
                        sw.WriteLine("Serial,Tipo,Tamanho,PotenciaCV,AvaliacaoInicial,Prioridade,DataEntrada");
                        foreach (var r in list)
                        {
                            var line = $"\"{r.Serial}\",\"{r.Tipo}\",\"{r.Tamanho}\",{r.PotenciaCV},\"{r.AvaliacaoInicial.Replace("\"","'")}\",\"{r.Prioridade}\",\"{r.DataEntrada:yyyy-MM-dd HH:mm}\"";
                            sw.WriteLine(line);
                        }
                    }
                    MessageBox.Show("Exportado com sucesso.");
                }
            }
        }

        private void BtnPesquisa_Click(object sender, EventArgs e)
        {
            var chave = txtPesquisa.Text.Trim();
            var list = DataStore.Load();
            var filtrado = list.Where(x => x.Serial.Contains(chave, StringComparison.OrdinalIgnoreCase)).OrderByDescending(x => x.DataEntrada).ToList();
            bs.DataSource = filtrado;
            dgv.DataSource = bs;
        }

        private void BtnLimparPesquisa_Click(object sender, EventArgs e)
        {
            txtPesquisa.Text = "";
            LoadDataGrid();
        }

        private void Dgv_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var sel = dgv.Rows[e.RowIndex].DataBoundItem as PumpRecord;
            if (sel == null) return;
            txtSerial.Text = sel.Serial;
            txtTipo.Text = sel.Tipo;
            cbTamanho.SelectedItem = sel.Tamanho;
            txtPotencia.Text = sel.PotenciaCV.ToString();
            txtAvaliacao.Text = sel.AvaliacaoInicial;
        }

        private void BtnPriorizar_Click(object sender, EventArgs e)
        {
            var list = DataStore.Load();
            foreach (var r in list)
            {
                r.Prioridade = CalcularPrioridade(r.Tamanho, r.PotenciaCV, r.AvaliacaoInicial);
            }
            DataStore.Save();
            LoadDataGrid();
            MessageBox.Show("Prioridades atualizadas com base na avaliação inicial e características.");
        }

        private string CalcularPrioridade(string tamanho, decimal potencia, string avaliacao)
        {
            if (string.IsNullOrWhiteSpace(avaliacao)) return "Média";
            var a = avaliacao.ToLower();
            int score = 0;
            string[] rapido = new[] { "troca de selo", "troca selo", "selos", "limpeza", "colagem", "ajuste", "desgaste leve", "descolamento", "polimento" };
            foreach (var p in rapido) if (a.Contains(p)) score += 2;

            string[] medio = new[] { "ruído", "não liga", "trava", "vibr", "parece" };
            foreach (var p in medio) if (a.Contains(p)) score += 1;

            string[] lento = new[] { "eixo quebrado", "carcaça", "vazamento", "fundição", "trinca", "solda", "substituição de rotor", "danificado" };
            foreach (var p in lento) if (a.Contains(p)) score -= 2;

            if (tamanho.Equals("Pequena", StringComparison.OrdinalIgnoreCase)) score += 1;
            else if (tamanho.Equals("Grande", StringComparison.OrdinalIgnoreCase)) score -= 1;

            if (potencia < 5) score += 1;
            else if (potencia > 50) score -= 1;

            if (score >= 3) return "Alta";
            if (score >= 1) return "Média";
            return "Baixa";
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }
}
