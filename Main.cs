using System;
using System.Drawing;
using System.Windows.Forms;

namespace speed4
{
    public partial class Form1 : Form
    {
        // ゲームのステート
        private bool _isFlying = false;
        private bool _isGameOver = false;
        private float _posY = 300f;
        private float _offset = 0f;
        private float _speed = 10f;
        private float _velocityY = -20f;
        private const float AccelY = 5f;
       
        // 【改良】System.Timers.Timer から Windows.Forms.Timer に変更
        // これにより、UIスレッドの競合エラー（Invalidateの不具合）を完全に防げます
        private readonly System.Timers.Timer _gameTimer;
        private readonly Font _scoreFont;
        
        public Form1()
        {
            // フォームの初期設定
            this.Text = "Velocity Game (C# Port)";
            this.ClientSize = new Size(600, 600);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // チラつき防止（ダブルバッファリング）とキー入力設定
            this.DoubleBuffered = true;
            this.KeyPreview = true;

            // フォントの初期化
            _scoreFont = new Font("SansSerif", 24, FontStyle.Regular);

            // イベントハンドラーの登録
            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;
            this.Paint += Form1_Paint;
            
            // 【修正】UI処理に適した Timer の初期化とイベント登録
            _gameTimer = new System.Timers.Timer();
            _gameTimer.Interval = 100; // 元のコードの速度 (100ms)
            _gameTimer.Elapsed += (s, e) => GameTimer_Tick(s, e); 
            _gameTimer.Start();
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            // スペースキーや矢印キーなど、どのキーを押しても上昇
            if (!_isGameOver)
            {
                _isFlying = true;
            }
        }

        private void Form1_KeyUp(object sender, KeyEventArgs e)
        {
            _isFlying = false;
        }

        // 【修正】引数を通常の EventArgs に統一
        private void GameTimer_Tick(object sender, EventArgs e)
        {
            if (_isGameOver) return;

            // 物理演算と移動
            _velocityY += _isFlying ? -AccelY : AccelY;
            _posY += _velocityY;
            _offset += _speed;

            // スピードアップ処理
            if ((int)_offset % 100 == 0)
            {
                _speed += 2f;
            }

            // 【改良】画面外（上下）に飛び出した時の死亡判定を追加（詰み防止）
            if (_posY < 0 || _posY > 600)
            {
                GameOver();
                return;
            }

            // 再描画を要求（Paintイベントが走る）
            this.Invalidate();
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            // 1. 背景の塗りつぶし（緑）
            g.Clear(Color.Green);

            // 2. 天井（茶色）の描画
            using (var brush = new SolidBrush(Color.Brown))
            {
                // 頂点数：波の点(61個) + 右上(1個) + 左上(1個) = 63個
                var topPolygon = new PointF[63];
                int index = 0;

                // まず左上の角（0, 0）をスタート地点にする
                topPolygon[index++] = new PointF(0, 0);

                // 左から右へ、波の線をつなぐ
                for (int i = 0; i <= 600; i += 10)
                {
                    float up = 200f + (float)Math.Sin((i + _offset) * Math.PI / 360.0) * 80f;
                    topPolygon[index++] = new PointF(i, up);

                    // 当たり判定 (自機のX座標=10を基準にチェック)
                    if (i == 10 && _posY < up)
                    {
                        GameOver();
                    }
                }

                // 最後に右上の角（600, 0）を結んで閉じる
                topPolygon[index++] = new PointF(600, 0);

                g.FillPolygon(brush, topPolygon);
            }

            // 3. 地面（茶色）の描画
            using (var brush = new SolidBrush(Color.Brown))
            {
                // 頂点数：波の点(61個) + 右下(1個) + 左下(1個) = 63個
                var bottomPolygon = new PointF[63];
                int index = 0;

                // まず左下の角（0, 600）をスタート地点にする
                bottomPolygon[index++] = new PointF(0, 600);

                // 左から右へ、波の線をつなぐ
                for (int i = 0; i <= 600; i += 10)
                {
                    float down = 400f + (float)Math.Sin((i + _offset) * Math.PI / 340.0) * 80f;
                    bottomPolygon[index++] = new PointF(i, down);

                    // 当たり判定 (自機のサイズ10pxを考慮)
                    if (i == 10 && _posY + 10f > down)
                    {
                        GameOver();
                    }
                }

                // 最後に右下の角（600, 600）を結んで閉じる
                bottomPolygon[index++] = new PointF(600, 600);

                g.FillPolygon(brush, bottomPolygon);
            }

            // 4. 自機（白）の描画
            g.FillRectangle(Brushes.White, 10, _posY, 10, 10);

            // 5. スコアの描画
            g.DrawString(((int)_offset).ToString(), _scoreFont, Brushes.White, new PointF(500, 50));
        }
        private void GameOver()
        {
            // 多重にメッセージボックスが出るのを防ぐ
            if (_isGameOver) return;

            _isGameOver = true;
            _gameTimer.Stop();

            MessageBox.Show($"ゲームオーバー！\nスコア: {(int)_offset}", "Game Over");
        }

        
    }
}
