using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace lab_5
{
    public partial class Form1 : Form
    {
        private Graph myGraph = new Graph();
        private int nodeCounter = 0;

        private PictureBox pictureBox;
        private RichTextBox logBox;
        private ComboBox modeCombo;
        private TextBox txtWeight;
        private Button btnRun, btnGenRandom, btnAutoPlay, btnClear;
        private NumericUpDown numVertexCount, numDelay;
        private ComboBox comboSource, comboSink, comboDijkstraStart, comboDijkstraEnd;
        private RadioButton rbUndirected, rbDirected;

        private Node selectedNode = null;
        private Node draggedNode = null;
        private PointF dragStartMousePos;

        private List<GraphState> currentSteps = new List<GraphState>();
        private int currentStepIndex = 0;
        private string currentAlgorithm = "";
        private System.Windows.Forms.Timer stepTimer;

        public Form1()
        {
            InitializeUI();
        }

        protected override void Dispose(bool disposing) { base.Dispose(disposing); }

        private void InitializeUI()
        {
            Color bgColor = Color.FromArgb(45, 45, 48);
            Color panelColor = Color.FromArgb(55, 55, 60);
            Color textColor = Color.FromArgb(230, 230, 230);
            Color btnColor = Color.FromArgb(70, 70, 75);
            Color canvasColor = Color.FromArgb(35, 35, 40);
            Color logBgColor = Color.FromArgb(25, 25, 28);

            this.Text = "Визуализация алгоритмов на графах";
            this.Size = new Size(1350, 950);
            this.BackColor = bgColor;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.WindowState = FormWindowState.Maximized;

            stepTimer = new System.Windows.Forms.Timer();
            stepTimer.Tick += (s, e) => NextStep();

            Panel controlPanel = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = panelColor, Padding = new Padding(15), AutoScroll = true };
            int y = 10;

            Label CreateLabel(string text, bool isBold = false)
            {
                return new Label { Text = text, Top = y, Left = 10, Width = 290, ForeColor = textColor, Font = new Font("Segoe UI", 9.5f, isBold ? FontStyle.Bold : FontStyle.Regular) };
            }

            controlPanel.Controls.Add(CreateLabel("Тип графа", true)); y += 25;
            rbUndirected = new RadioButton { Text = "Неориентированный", Top = y, Left = 10, Width = 140, ForeColor = textColor, Checked = true };
            rbDirected = new RadioButton { Text = "Ориентированный", Top = y, Left = 150, Width = 140, ForeColor = textColor };
            rbUndirected.CheckedChanged += (s, e) => { myGraph.IsDirected = rbDirected.Checked; pictureBox.Invalidate(); };
            rbDirected.CheckedChanged += (s, e) => { myGraph.IsDirected = rbDirected.Checked; pictureBox.Invalidate(); };
            controlPanel.Controls.Add(rbUndirected);
            controlPanel.Controls.Add(rbDirected); y += 30;

            controlPanel.Controls.Add(CreateLabel("Режим редактирования", true)); y += 25;
            modeCombo = new ComboBox { Top = y, Left = 10, Width = 290, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = btnColor, ForeColor = textColor };
            modeCombo.Items.AddRange(new string[] { "Добавить вершину", "Добавить ребро", "Удалить элемент", "Переместить вершину" });
            modeCombo.SelectedIndex = 0;
            controlPanel.Controls.Add(modeCombo); y += 35;

            controlPanel.Controls.Add(CreateLabel("Вес / Пропускная способность")); y += 25;
            txtWeight = new TextBox { Top = y, Left = 10, Width = 290, Text = "1", BackColor = btnColor, ForeColor = textColor, BorderStyle = BorderStyle.FixedSingle };
            controlPanel.Controls.Add(txtWeight); y += 35;

            controlPanel.Controls.Add(CreateLabel("Кол-во вершин:")); y += 25;
            numVertexCount = new NumericUpDown { Top = y, Left = 10, Width = 80, Minimum = 3, Maximum = 20, Value = 6, BackColor = btnColor, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            btnGenRandom = new Button { Text = "🎲 Сгенерировать", Top = y, Left = 100, Width = 200, Height = 25, BackColor = btnColor, ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnGenRandom.FlatAppearance.BorderSize = 0;
            btnGenRandom.Click += (s, e) => GenerateRandomGraph((int)numVertexCount.Value);
            controlPanel.Controls.Add(numVertexCount);
            controlPanel.Controls.Add(btnGenRandom); y += 40;

            controlPanel.Controls.Add(CreateLabel("Файлы", true)); y += 25;
            Button btnSave = new Button { Text = "💾 Сохранить граф", Top = y, Left = 10, Width = 290, Height = 30, BackColor = btnColor, ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnSave.Click += (s, e) => SaveGraph();
            controlPanel.Controls.Add(btnSave); y += 35;

            Button btnLoad = new Button { Text = "📂 Загрузить граф", Top = y, Left = 10, Width = 290, Height = 30, BackColor = btnColor, ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnLoad.Click += (s, e) => LoadGraph();
            controlPanel.Controls.Add(btnLoad); y += 35;

            Button btnImportCSV = new Button { Text = "📊 Импорт из CSV матрицы", Top = y, Left = 10, Width = 290, Height = 30, BackColor = btnColor, ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnImportCSV.Click += (s, e) => ImportCSV();
            controlPanel.Controls.Add(btnImportCSV); y += 35;

            btnClear = new Button { Text = "🗑 Очистить граф и логи", Top = y, Left = 10, Width = 290, Height = 30, BackColor = Color.FromArgb(100, 50, 50), ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnClear.Click += (s, e) => {
                StopAutoPlay();
                myGraph = new Graph();
                nodeCounter = 0;
                pictureBox.Invalidate();
                logBox.Clear();
                UpdateComboBoxes();
            };
            controlPanel.Controls.Add(btnClear); y += 40;

            controlPanel.Controls.Add(CreateLabel("Алгоритмы", true)); y += 25;

            Button MakeAlgoBtn(string text, string algo)
            {
                Button b = new Button { Text = text, Top = y, Left = 10, Width = 290, Height = 30, BackColor = Color.FromArgb(50, 70, 90), ForeColor = textColor, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (s, e) => StartAlgorithm(algo);
                y += 35;
                return b;
            }

            controlPanel.Controls.Add(MakeAlgoBtn("Обход в ширину (BFS)", "BFS"));
            controlPanel.Controls.Add(MakeAlgoBtn("Обход в глубину (DFS)", "DFS"));
            controlPanel.Controls.Add(MakeAlgoBtn("Мин. остовное дерево (MST)", "MST"));

            Button btnSaveMST = new Button { Text = "💾 Сохранить MST в файл", Top = y, Left = 10, Width = 290, Height = 30, BackColor = Color.FromArgb(50, 70, 90), ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnSaveMST.Click += (s, e) => SaveMST();
            controlPanel.Controls.Add(btnSaveMST); y += 35;

            Button btnMatrices = new Button { Text = "Показать матрицы", Top = y, Left = 10, Width = 290, Height = 30, BackColor = Color.FromArgb(50, 70, 90), ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnMatrices.Click += (s, e) => ShowMatrices();
            controlPanel.Controls.Add(btnMatrices); y += 40;

            controlPanel.Controls.Add(CreateLabel("Максимальный поток (S -> T):", true)); y += 25;
            comboSource = new ComboBox { Top = y, Left = 10, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = btnColor, ForeColor = textColor };
            comboSink = new ComboBox { Top = y, Left = 160, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = btnColor, ForeColor = textColor };
            Button btnMaxFlow = new Button { Text = "Запустить Макс. Поток", Top = y + 35, Left = 10, Width = 290, Height = 30, BackColor = Color.FromArgb(50, 70, 90), ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnMaxFlow.Click += (sender, e) => {
                if (comboSource.SelectedItem is Node src && comboSink.SelectedItem is Node dest)
                    StartAlgorithm("MAXFLOW", src, dest);
                else MessageBox.Show("Выберите Источник и Сток!");
            };
            controlPanel.Controls.Add(comboSource); controlPanel.Controls.Add(comboSink); controlPanel.Controls.Add(btnMaxFlow); y += 75;

            controlPanel.Controls.Add(CreateLabel("Поиск кратчайшего пути (Дейкстра):", true)); y += 25;
            comboDijkstraStart = new ComboBox { Top = y, Left = 10, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = btnColor, ForeColor = textColor };
            comboDijkstraEnd = new ComboBox { Top = y, Left = 160, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = btnColor, ForeColor = textColor };
            Button btnDijkstra = new Button { Text = "Найти кратчайший путь", Top = y + 35, Left = 10, Width = 290, Height = 30, BackColor = Color.FromArgb(50, 70, 90), ForeColor = textColor, FlatStyle = FlatStyle.Flat };
            btnDijkstra.Click += (sender, e) => {
                if (comboDijkstraStart.SelectedItem is Node startN && comboDijkstraEnd.SelectedItem is Node endN)
                    StartAlgorithm("DIJKSTRA", startN, endN);
                else MessageBox.Show("Выберите начальную и конечную вершины!");
            };
            controlPanel.Controls.Add(comboDijkstraStart); controlPanel.Controls.Add(comboDijkstraEnd); controlPanel.Controls.Add(btnDijkstra); y += 75;

            controlPanel.Controls.Add(CreateLabel("Воспроизведение шагов", true)); y += 25;

            btnAutoPlay = new Button { Text = "▶ Авто-воспроизведение", Top = y, Left = 10, Width = 150, Height = 35, BackColor = Color.FromArgb(60, 90, 60), ForeColor = textColor, FlatStyle = FlatStyle.Flat, Enabled = false };
            btnAutoPlay.Click += (s, e) => ToggleAutoPlay();
            controlPanel.Controls.Add(btnAutoPlay);

            Label lblDelay = new Label { Text = "Мс:", Top = y + 9, Left = 165, Width = 25, ForeColor = Color.LightGray, Font = new Font("Segoe UI", 8.5f) };
            controlPanel.Controls.Add(lblDelay);

            numDelay = new NumericUpDown
            {
                Top = y + 7,
                Left = 195,
                Width = 105,
                Minimum = 100,
                Maximum = 5000,
                Value = 800,
                Increment = 100,
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9)
            };
            numDelay.ValueChanged += (s, e) => { if (stepTimer.Enabled) stepTimer.Interval = (int)numDelay.Value; };
            controlPanel.Controls.Add(numDelay);
            y += 45;

            btnRun = new Button { Text = "СЛЕДУЮЩИЙ ШАГ (Вручную)", Top = y, Left = 10, Width = 290, Height = 40, BackColor = Color.FromArgb(46, 139, 87), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Enabled = false };
            btnRun.Click += (s, e) => NextStep();
            controlPanel.Controls.Add(btnRun);

            pictureBox = new PictureBox { Dock = DockStyle.Fill, BackColor = canvasColor };
            pictureBox.Paint += PictureBox_Paint;
            pictureBox.MouseDown += PictureBox_MouseDown;
            pictureBox.MouseMove += PictureBox_MouseMove;
            pictureBox.MouseUp += PictureBox_MouseUp;
            pictureBox.MouseClick += PictureBox_MouseClick;

            Panel logPanel = new Panel { Dock = DockStyle.Right, Width = 350, BackColor = panelColor, Padding = new Padding(10) };
            Label lblLog = new Label { Text = "Журнал", Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Top, Height = 30, ForeColor = textColor };
            logBox = new RichTextBox { Dock = DockStyle.Fill, BackColor = logBgColor, ForeColor = Color.LightGreen, Font = new Font("Consolas", 10), BorderStyle = BorderStyle.None, ReadOnly = true };
            logPanel.Controls.Add(logBox);
            logPanel.Controls.Add(lblLog);

            this.Controls.Add(pictureBox);
            this.Controls.Add(logPanel);
            this.Controls.Add(controlPanel);
        }

        private void UpdateComboBoxes()
        {
            comboSource.Items.Clear(); comboSink.Items.Clear();
            comboDijkstraStart.Items.Clear(); comboDijkstraEnd.Items.Clear();
            foreach (var n in myGraph.Nodes)
            {
                comboSource.Items.Add(n); comboSink.Items.Add(n);
                comboDijkstraStart.Items.Add(n); comboDijkstraEnd.Items.Add(n);
            }
            if (myGraph.Nodes.Count > 0)
            {
                comboSource.SelectedIndex = 0;
                comboSink.SelectedIndex = myGraph.Nodes.Count - 1;
                comboDijkstraStart.SelectedIndex = 0;
                comboDijkstraEnd.SelectedIndex = myGraph.Nodes.Count - 1;
            }
        }

        private void PictureBox_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            GraphState currentState = (currentSteps.Count > 0 && currentStepIndex > 0)
                ? currentSteps[Math.Min(currentStepIndex - 1, currentSteps.Count - 1)]
                : new GraphState();

            float nodeRadius = 22f;

            foreach (var edge in myGraph.Edges)
            {
                bool isHigh = currentState.HighlightedEdges.Contains(edge);
                Color lineColor = isHigh ? Color.Orange : Color.Gray;
                int thickness = isHigh ? 4 : 2;

                using (Pen pen = new Pen(lineColor, thickness))
                {
                    if (myGraph.IsDirected && edge.From != edge.To)
                    {
                        pen.CustomEndCap = new AdjustableArrowCap(5, 5, true);

                        float dx = edge.To.Position.X - edge.From.Position.X;
                        float dy = edge.To.Position.Y - edge.From.Position.Y;
                        float length = (float)Math.Sqrt(dx * dx + dy * dy);

                        if (length > nodeRadius)
                        {
                            float sin = dy / length;
                            float cos = dx / length;
                            PointF endPoint = new PointF(
                                edge.To.Position.X - nodeRadius * cos,
                                edge.To.Position.Y - nodeRadius * sin
                            );
                            g.DrawLine(pen, edge.From.Position, endPoint);
                        }
                    }
                    else
                    {
                        g.DrawLine(pen, edge.From.Position, edge.To.Position);
                    }
                }

                float midX = (edge.From.Position.X + edge.To.Position.X) / 2;
                float midY = (edge.From.Position.Y + edge.To.Position.Y) / 2;
                string label = currentAlgorithm == "MAXFLOW" ? $"{edge.Flow}/{edge.Capacity}" : edge.Weight.ToString();

                SizeF textSize = g.MeasureString(label, this.Font);
                g.FillRectangle(new SolidBrush(Color.FromArgb(45, 45, 48)), midX - textSize.Width / 2, midY - textSize.Height / 2, textSize.Width, textSize.Height);
                g.DrawString(label, this.Font, Brushes.Orange, midX - textSize.Width / 2, midY - textSize.Height / 2);
            }

            foreach (var node in myGraph.Nodes)
            {
                Color fillColor = Color.FromArgb(70, 130, 180);
                if (currentState.VisitedNodes.Contains(node)) fillColor = Color.LightGreen;
                if (currentState.MSTNodes.Contains(node)) fillColor = Color.Gold;
                if (node == selectedNode || node == draggedNode) fillColor = Color.Orange;

                using (SolidBrush brush = new SolidBrush(fillColor))
                using (Pen pen = new Pen(Color.FromArgb(200, 200, 200), 2))
                {
                    g.FillEllipse(brush, node.Position.X - nodeRadius, node.Position.Y - nodeRadius, nodeRadius * 2, nodeRadius * 2);
                    g.DrawEllipse(pen, node.Position.X - nodeRadius, node.Position.Y - nodeRadius, nodeRadius * 2, nodeRadius * 2);
                }

                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(node.Name, new Font("Segoe UI", 11, FontStyle.Bold), Brushes.White, node.Position, sf);
            }
        }

        private void PictureBox_MouseDown(object sender, MouseEventArgs e)
        {
            if (modeCombo.SelectedIndex == 3)
            {
                draggedNode = myGraph.Nodes.FirstOrDefault(n => Math.Pow(n.Position.X - e.X, 2) + Math.Pow(n.Position.Y - e.Y, 2) <= 22 * 22);
                if (draggedNode != null) dragStartMousePos = new PointF(e.X, e.Y);
            }
        }

        private void PictureBox_MouseMove(object sender, MouseEventArgs e)
        {
            if (draggedNode != null)
            {
                float dx = e.X - dragStartMousePos.X;
                float dy = e.Y - dragStartMousePos.Y;
                draggedNode.Position = new PointF(draggedNode.Position.X + dx, draggedNode.Position.Y + dy);
                dragStartMousePos = new PointF(e.X, e.Y);
                pictureBox.Invalidate();
            }
        }

        private void PictureBox_MouseUp(object sender, MouseEventArgs e) { draggedNode = null; }

        private void PictureBox_MouseClick(object sender, MouseEventArgs e)
        {
            StopAutoPlay();

            if (modeCombo.SelectedIndex == 0)
            {
                string name = ((char)('A' + nodeCounter)).ToString();
                myGraph.Nodes.Add(new Node(name, e.X, e.Y));
                nodeCounter++;
                UpdateComboBoxes();
                pictureBox.Invalidate();
            }
            else if (modeCombo.SelectedIndex == 1)
            {
                Node clicked = myGraph.Nodes.FirstOrDefault(n => Math.Pow(n.Position.X - e.X, 2) + Math.Pow(n.Position.Y - e.Y, 2) <= 22 * 22);
                if (clicked != null)
                {
                    if (selectedNode == null) selectedNode = clicked;
                    else
                    {
                        if (int.TryParse(txtWeight.Text, out int weight))
                        {
                            if (myGraph.IsDirected)
                            {
                                if (!myGraph.Edges.Any(ed => ed.From == selectedNode && ed.To == clicked))
                                    myGraph.Edges.Add(new Edge(selectedNode, clicked, weight));
                            }
                            else
                            {
                                if (!myGraph.Edges.Any(ed => (ed.From == selectedNode && ed.To == clicked) || (ed.From == clicked && ed.To == selectedNode)))
                                    myGraph.Edges.Add(new Edge(selectedNode, clicked, weight));
                            }
                        }
                        selectedNode = null;
                    }
                    pictureBox.Invalidate();
                }
            }
            else if (modeCombo.SelectedIndex == 2)
            {
                Node clickedNode = myGraph.Nodes.FirstOrDefault(n => Math.Pow(n.Position.X - e.X, 2) + Math.Pow(n.Position.Y - e.Y, 2) <= 22 * 22);
                if (clickedNode != null)
                {
                    myGraph.Nodes.Remove(clickedNode);
                    myGraph.Edges.RemoveAll(ed => ed.From == clickedNode || ed.To == clickedNode);
                    UpdateComboBoxes();
                }
                else
                {
                    Edge clickedEdge = myGraph.Edges.FirstOrDefault(ed => DistanceToSegment(new PointF(e.X, e.Y), ed.From.Position, ed.To.Position) < 8);
                    if (clickedEdge != null) myGraph.Edges.Remove(clickedEdge);
                }
                pictureBox.Invalidate();
            }
        }

        private void StartAlgorithm(string algo, Node start = null, Node end = null)
        {
            StopAutoPlay();

            if (algo == "MST" && myGraph.IsDirected)
            {
                MessageBox.Show("Алгоритм Краскала не работает на ориентированных графах. Переключитесь на неориентированный граф.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (algo == "MAXFLOW" && !myGraph.IsDirected)
            {
                MessageBox.Show("Алгоритм Форда-Фалкерсона работает только на ориентированных графах (транспортных сетях). Переключитесь на ориентированный граф.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if ((algo == "BFS" || algo == "DFS" || algo == "DIJKSTRA") && myGraph.IsDirected && start != null && end != null)
            {
                if (!myGraph.IsReachable(start, end))
                {
                    MessageBox.Show("Конечная вершина недостижима из начальной (учитывая направления ребер).", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            currentAlgorithm = algo;
            logBox.AppendText($"\n--- Запуск {algo} ---\n");

            if (myGraph.Nodes.Count == 0) { logBox.AppendText("Граф пуст!\n"); return; }

            Node startNode = start ?? myGraph.Nodes[0];
            Node endNode = end ?? myGraph.Nodes[myGraph.Nodes.Count - 1];

            if (algo == "BFS") currentSteps = Algorithms.BFS(myGraph, startNode);
            else if (algo == "DFS") currentSteps = Algorithms.DFS(myGraph, startNode);
            else if (algo == "MST") currentSteps = Algorithms.KruskalMST(myGraph);
            else if (algo == "MAXFLOW") currentSteps = Algorithms.MaxFlow(myGraph, startNode, endNode);
            else if (algo == "DIJKSTRA") currentSteps = Algorithms.Dijkstra(myGraph, startNode, endNode);

            currentStepIndex = 0;
            btnRun.Enabled = true;
            btnAutoPlay.Enabled = true;
            pictureBox.Invalidate();
        }

        private void NextStep()
        {
            if (currentStepIndex < currentSteps.Count)
            {
                logBox.AppendText(currentSteps[currentStepIndex].Description + "\n");
                logBox.ScrollToCaret();
                currentStepIndex++;
                pictureBox.Invalidate();
            }
            else
            {
                StopAutoPlay();
                btnRun.Enabled = false;
                btnAutoPlay.Enabled = false;
                logBox.AppendText("--- Завершено ---\n");
                logBox.ScrollToCaret();
            }
        }

        private void ToggleAutoPlay()
        {
            if (stepTimer.Enabled) StopAutoPlay();
            else
            {
                if (currentSteps.Count == 0 || currentStepIndex >= currentSteps.Count) return;
                stepTimer.Interval = (int)numDelay.Value;
                stepTimer.Start();
                btnAutoPlay.Text = "⏸ Пауза";
            }
        }

        private void StopAutoPlay()
        {
            stepTimer.Stop();
            if (btnAutoPlay != null) btnAutoPlay.Text = "▶ Авто-воспроизведение";
        }

        private void GenerateRandomGraph(int numNodes)
        {
            StopAutoPlay();
            myGraph = new Graph { IsDirected = rbDirected.Checked };
            nodeCounter = 0;

            logBox.AppendText($"\n--- Сгенерирован {(myGraph.IsDirected ? "ориентированный" : "неориентированный")} граф ({numNodes} вершин) ---\n");

            Random rnd = new Random();
            int centerX = pictureBox.Width / 2;
            int centerY = pictureBox.Height / 2;
            int radius = Math.Min(centerX, centerY) - 80;
            if (radius < 50) radius = 150;

            for (int i = 0; i < numNodes; i++)
            {
                double angle = 2 * Math.PI * i / numNodes;
                float x = (float)(centerX + radius * Math.Cos(angle));
                float y = (float)(centerY + radius * Math.Sin(angle));
                string name = ((char)('A' + i)).ToString();
                myGraph.Nodes.Add(new Node(name, x, y));
                nodeCounter++;
            }

            for (int i = 1; i < numNodes; i++)
            {
                int target = rnd.Next(0, i);
                myGraph.Edges.Add(new Edge(myGraph.Nodes[i], myGraph.Nodes[target], rnd.Next(1, 10)));
            }

            int extraEdges = rnd.Next(numNodes / 2, numNodes);
            for (int i = 0; i < extraEdges; i++)
            {
                var n1 = myGraph.Nodes[rnd.Next(myGraph.Nodes.Count)];
                var n2 = myGraph.Nodes[rnd.Next(myGraph.Nodes.Count)];
                if (n1 != n2)
                {
                    if (myGraph.IsDirected)
                    {
                        if (!myGraph.Edges.Any(e => e.From == n1 && e.To == n2))
                            myGraph.Edges.Add(new Edge(n1, n2, rnd.Next(1, 10)));
                    }
                    else
                    {
                        if (!myGraph.Edges.Any(e => (e.From == n1 && e.To == n2) || (e.From == n2 && e.To == n1)))
                            myGraph.Edges.Add(new Edge(n1, n2, rnd.Next(1, 10)));
                    }
                }
            }

            UpdateComboBoxes();
            pictureBox.Invalidate();
        }

        private float DistanceToSegment(PointF p, PointF p1, PointF p2)
        {
            float dx = p2.X - p1.X; float dy = p2.Y - p1.Y;
            if ((dx == 0) && (dy == 0)) return (float)Math.Sqrt(Math.Pow(p.X - p1.X, 2) + Math.Pow(p.Y - p1.Y, 2));
            float t = ((p.X - p1.X) * dx + (p.Y - p1.Y) * dy) / (dx * dx + dy * dy);
            t = Math.Max(0, Math.Min(1, t));
            return (float)Math.Sqrt(Math.Pow(p.X - (p1.X + t * dx), 2) + Math.Pow(p.Y - (p1.Y + t * dy), 2));
        }

        private void ShowMatrices()
        {
            if (myGraph.Nodes.Count == 0) return;
            logBox.AppendText($"\n--- МАТРИЦА СМЕЖНОСТИ ({(myGraph.IsDirected ? "Ориентированный" : "Неориентированный")}) ---\n");
            var nodes = myGraph.Nodes;
            logBox.AppendText("  " + string.Join(" ", nodes.Select(n => n.Name)) + "\n");
            foreach (var n1 in nodes)
            {
                logBox.AppendText(n1.Name + " ");
                foreach (var n2 in nodes)
                {
                    var edge = myGraph.IsDirected
                        ? myGraph.Edges.FirstOrDefault(e => e.From == n1 && e.To == n2)
                        : myGraph.Edges.FirstOrDefault(e => (e.From == n1 && e.To == n2) || (e.From == n2 && e.To == n1));
                    logBox.AppendText((edge != null ? edge.Weight : 0) + " ");
                }
                logBox.AppendText("\n");
            }
            logBox.ScrollToCaret();
        }

        private void SaveGraph()
        {
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*", FileName = "graph.json" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    var sg = new SerializableGraph { IsDirected = myGraph.IsDirected };
                    foreach (var n in myGraph.Nodes) sg.Nodes.Add(new SerializableNode { Name = n.Name, X = n.Position.X, Y = n.Position.Y });
                    foreach (var e in myGraph.Edges) sg.Edges.Add(new SerializableEdge { FromName = e.From.Name, ToName = e.To.Name, Weight = e.Weight });
                    File.WriteAllText(sfd.FileName, JsonSerializer.Serialize(sg, new JsonSerializerOptions { WriteIndented = true }));
                    logBox.AppendText($"\n--- Граф сохранен: {sfd.FileName} ---\n");
                }
            }
        }

        private void LoadGraph()
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string json = File.ReadAllText(ofd.FileName);
                        var sg = JsonSerializer.Deserialize<SerializableGraph>(json);
                        myGraph = new Graph { IsDirected = sg.IsDirected };
                        if (myGraph.IsDirected) rbDirected.Checked = true; else rbUndirected.Checked = true;
                        nodeCounter = 0;
                        if (sg != null)
                        {
                            foreach (var sn in sg.Nodes) { myGraph.Nodes.Add(new Node(sn.Name, sn.X, sn.Y)); nodeCounter++; }
                            foreach (var se in sg.Edges)
                            {
                                var from = myGraph.Nodes.First(n => n.Name == se.FromName);
                                var to = myGraph.Nodes.First(n => n.Name == se.ToName);
                                myGraph.Edges.Add(new Edge(from, to, se.Weight));
                            }
                        }
                        UpdateComboBoxes();
                        pictureBox.Invalidate();
                        logBox.AppendText($"\n--- Граф загружен: {ofd.FileName} ---\n");
                        logBox.ScrollToCaret();
                    }
                    catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
                }
            }
        }

        private void SaveMST()
        {
            var mstState = currentSteps.LastOrDefault(st => st.HighlightedEdges.Any());
            if (mstState == null) { MessageBox.Show("Сначала запустите алгоритм MST!"); return; }
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "JSON Files (*.json)|*.json" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    var mstEdges = mstState.HighlightedEdges.Select(ed => new SerializableEdge { FromName = ed.From.Name, ToName = ed.To.Name, Weight = ed.Weight }).ToList();
                    File.WriteAllText(sfd.FileName, JsonSerializer.Serialize(new { MST = mstEdges }, new JsonSerializerOptions { WriteIndented = true }));
                    logBox.AppendText($"\n--- MST сохранен: {sfd.FileName} ---\n");
                }
            }
        }

        private void ImportCSV()
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "CSV Files (*.csv)|*.csv" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    var lines = File.ReadAllLines(ofd.FileName);
                    myGraph = new Graph { IsDirected = rbDirected.Checked };
                    nodeCounter = 0;
                    int n = lines.Length;
                    for (int i = 0; i < n; i++)
                    {
                        myGraph.Nodes.Add(new Node(((char)('A' + i)).ToString(), 100 + i * 100, 100 + i * 50));
                        nodeCounter++;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        var vals = lines[i].Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int j = 0; j < n; j++)
                        {
                            if (i >= vals.Length) break;
                            if (int.TryParse(vals[j], out int w) && w > 0)
                            {
                                if (myGraph.IsDirected || i <= j)
                                {
                                    myGraph.Edges.Add(new Edge(myGraph.Nodes[i], myGraph.Nodes[j], w));
                                }
                            }
                        }
                    }
                    UpdateComboBoxes();
                    pictureBox.Invalidate();
                    logBox.AppendText($"\n--- Граф загружен из CSV: {ofd.FileName} ---\n");
                }
            }
        }
    }
}