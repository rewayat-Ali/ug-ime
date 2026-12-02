using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace UgIME
{
    /// <summary>Editor for custom phrase expansions.</summary>
    public sealed class PhrasesForm : Form
    {
        readonly Phrases phrases;
        readonly ListView list = new ListView();
        readonly TextBox txtKey = new TextBox();
        readonly TextBox txtVal = new TextBox();
        readonly Label lblKey = new Label();
        readonly Label lblVal = new Label();
        readonly Label hint = new Label();

        public PhrasesForm(Phrases p)
        {
            phrases = p;
            Text = "短语管理 · ئىبارە تەھرىرلەش";
            ClientSize = new Size(720, 470);
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            Font = new Font(FontHelper.CnName, 9f);
            BackColor = Color.White;

            list.View = View.Details;
            list.FullRowSelect = true;
            list.GridLines = false;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.Bounds = new Rectangle(12, 12, 696, 210);
            list.Columns.Add("触发词 / تىرىك", 180);
            list.Columns.Add("展开为 / ئىبارە", 480);
            list.SelectedIndexChanged += delegate { LoadSelected(); };
            Controls.Add(list);

            lblKey.Text = "触发词（打完这个词按空格就展开）";
            lblKey.Bounds = new Rectangle(12, 232, 300, 18);
            Controls.Add(lblKey);

            lblVal.Text = "展开文本";
            lblVal.Bounds = new Rectangle(330, 232, 120, 18);
            Controls.Add(lblVal);

            txtKey.Bounds = new Rectangle(12, 252, 306, 28);
            txtKey.Font = FontHelper.Uy(12f);
            txtKey.RightToLeft = RightToLeft.Yes;
            Controls.Add(txtKey);

            txtVal.Bounds = new Rectangle(330, 252, 378, 90);
            txtVal.Font = FontHelper.Uy(12f);
            txtVal.RightToLeft = RightToLeft.Yes;
            txtVal.Multiline = true;
            txtVal.ScrollBars = ScrollBars.Vertical;
            Controls.Add(txtVal);

            Button btnAdd = new Button();
            btnAdd.Text = "新增 / 更新";
            btnAdd.Bounds = new Rectangle(12, 356, 110, 32);
            btnAdd.Click += delegate { SaveCurrent(); };
            Controls.Add(btnAdd);

            Button btnNew = new Button();
            btnNew.Text = "清空填写";
            btnNew.Bounds = new Rectangle(132, 356, 90, 32);
            btnNew.Click += delegate { list.SelectedItems.Clear(); txtKey.Text = ""; txtVal.Text = ""; txtKey.Focus(); };
            Controls.Add(btnNew);

            Button btnDel = new Button();
            btnDel.Text = "删除";
            btnDel.Bounds = new Rectangle(232, 356, 80, 32);
            btnDel.Click += delegate { DeleteSelected(); };
            Controls.Add(btnDel);

            Button btnImp = new Button();
            btnImp.Text = "导入 TSV";
            btnImp.Bounds = new Rectangle(322, 356, 90, 32);
            btnImp.Click += delegate { Import(); };
            Controls.Add(btnImp);

            Button btnExp = new Button();
            btnExp.Text = "导出 TSV";
            btnExp.Bounds = new Rectangle(422, 356, 90, 32);
            btnExp.Click += delegate { Export(); };
            Controls.Add(btnExp);

            Button btnClose = new Button();
            btnClose.Text = "关闭";
            btnClose.Bounds = new Rectangle(618, 356, 90, 32);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            hint.Text = "提示：触发词必须是你打出来的完整词（维文）。候选栏里也会优先显示这些短语。";
            hint.Bounds = new Rectangle(12, 400, 696, 40);
            hint.ForeColor = Color.FromArgb(120, 120, 130);
            Controls.Add(hint);

            Reload();
        }

        void Reload()
        {
            list.BeginUpdate();
            list.Items.Clear();
            foreach (KeyValuePair<string, string> kv in phrases.Sorted())
            {
                ListViewItem it = new ListViewItem(new string[] { kv.Key, kv.Value.Replace("\n", " ⏎ ") });
                it.Tag = kv.Key;
                list.Items.Add(it);
            }
            list.EndUpdate();
        }

        void LoadSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            string key = (string)list.SelectedItems[0].Tag;
            string val;
            if (phrases.TryExpand(key, out val)) { txtKey.Text = key; txtVal.Text = val; }
        }

        void SaveCurrent()
        {
            string k = txtKey.Text.Trim();
            string v = txtVal.Text.Trim();
            if (k.Length == 0 || v.Length == 0)
            {
                MessageBox.Show("触发词和展开文本都要填。", "UgIME");
                return;
            }
            phrases.Set(k, v);
            phrases.Save();
            Reload();
            txtKey.Text = k;
            txtVal.Text = v;
        }

        void DeleteSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            string key = (string)list.SelectedItems[0].Tag;
            if (MessageBox.Show("删除短语「" + key + "」？", "UgIME", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            phrases.Remove(key);
            phrases.Save();
            txtKey.Text = "";
            txtVal.Text = "";
            Reload();
        }

        void Import()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "TSV / 文本|*.tsv;*.txt|全部文件|*.*";
                if (d.ShowDialog() != DialogResult.OK) return;
                int n = 0;
                try
                {
                    foreach (string raw in File.ReadAllLines(d.FileName))
                    {
                        string line = raw.TrimEnd();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int tab = line.IndexOf('\t');
                        if (tab <= 0) continue;
                        phrases.Set(line.Substring(0, tab), line.Substring(tab + 1));
                        n++;
                    }
                    phrases.Save();
                    Reload();
                }
                catch (Exception ex) { MessageBox.Show("导入失败：" + ex.Message, "UgIME"); return; }
                MessageBox.Show("导入了 " + n + " 条。", "UgIME");
            }
        }

        void Export()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "TSV|*.tsv";
                d.FileName = "ugime-phrases.tsv";
                if (d.ShowDialog() != DialogResult.OK) return;
                try
                {
                    System.Text.StringBuilder sb = new System.Text.StringBuilder();
                    foreach (KeyValuePair<string, string> kv in phrases.Sorted())
                        sb.Append(kv.Key).Append('\t').Append(kv.Value.Replace("\n", " ")).Append(Environment.NewLine);
                    File.WriteAllText(d.FileName, sb.ToString(), new System.Text.UTF8Encoding(false));
                    MessageBox.Show("已导出。", "UgIME");
                }
                catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "UgIME"); }
            }
        }
    }
}
