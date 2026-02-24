using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Pathfinder.Core;

namespace App;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    private Texture2D _pixel;
    private SpriteFont _font;
    private Node[,] _grid;
    private EditMode _editMode = EditMode.Wall;
    private MouseState _prevMouse;

    private struct Button { public Rectangle Bounds; public string Label; public EditMode? Mode; }
    private Button[] _buttons;

    private float _speed = 0.5f;
    private bool _sliderDragging = false;
    private int _gridSize = 30;
    private bool _layoutDirty = false;

    private readonly SolverController _solver = new SolverController();
    private Rectangle _runBtn;

    private CornerResizeConstrainer _resizeConstrainer;

    private const int SidebarW    = 160;
    private const int GridSizeMin = 10, GridSizeMax = 60, GridSizeStep = 5;
    private const int InitialW    = 760, InitialH = 600;

    private int GridArea => Math.Max(200, Window.ClientBounds.Height);
    private int SidebarX => GridArea;
    private int CellSize  => GridArea / _gridSize;

    private Rectangle _sliderTrack;
    private Rectangle _sizeMinusBtn;
    private Rectangle _sizePlusBtn;
    private Rectangle _resetBtn;

    // -------------------------------------------------------------------------

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth  = InitialW;
        _graphics.PreferredBackBufferHeight = InitialH;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "A* Pathfinder";
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += (_, _) => _layoutDirty = true;
    }

    protected override void Initialize()
    {
        ReinitGrid();
        RebuildControls();
        base.Initialize();

        var form = System.Windows.Forms.Control.FromHandle(Window.Handle)
                       as System.Windows.Forms.Form;
        if (form != null) form.MaximizeBox = false;

        _resizeConstrainer = new CornerResizeConstrainer();
        _resizeConstrainer.AssignHandle(Window.Handle);
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _font = Content.Load<SpriteFont>("DefaultFont");
    }

    // -------------------------------------------------------------------------

    private void RebuildControls()
    {
        int sx = SidebarX;
        int bw = SidebarW - 20;

        _buttons = new Button[]
        {
            new Button { Bounds = new Rectangle(sx+10, 20,  bw, 36), Label = "Start", Mode = EditMode.Start },
            new Button { Bounds = new Rectangle(sx+10, 66,  bw, 36), Label = "End",   Mode = EditMode.End   },
            new Button { Bounds = new Rectangle(sx+10, 112, bw, 36), Label = "Wall",  Mode = EditMode.Wall  },
            new Button { Bounds = new Rectangle(sx+10, 158, bw, 36), Label = "Erase", Mode = EditMode.Erase },
            new Button { Bounds = new Rectangle(sx+10, 204, bw, 36), Label = "Clear", Mode = null           },
        };

        _sliderTrack  = new Rectangle(sx+15, 288, SidebarW-30, 6);
        _sizeMinusBtn = new Rectangle(sx+10, 368, 40, 36);
        _sizePlusBtn  = new Rectangle(sx+110, 368, 40, 36);
        _runBtn       = new Rectangle(sx+10, 424, bw, 36);
        _resetBtn     = new Rectangle(sx+10, 468, bw, 36);
    }

    private void ReinitGrid()
    {
        _solver.Stop();
        _grid = new Node[_gridSize, _gridSize];
        for (int x = 0; x < _gridSize; x++)
            for (int y = 0; y < _gridSize; y++)
                _grid[x, y] = new Node(x, y);
    }

    // -------------------------------------------------------------------------

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
            Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        if (_layoutDirty)
        {
            int h = Math.Max(200, Window.ClientBounds.Height);
            _graphics.PreferredBackBufferWidth  = h + SidebarW;
            _graphics.PreferredBackBufferHeight = h;
            _graphics.ApplyChanges();
            RebuildControls();
            _layoutDirty = false;
        }

        // Advance solver each frame
        _solver.Update(gameTime.ElapsedGameTime.TotalSeconds, _speed);

        var mouse      = Mouse.GetState();
        bool freshClick = mouse.LeftButton == ButtonState.Pressed &&
                          _prevMouse.LeftButton == ButtonState.Released;

        // Speed slider
        var sliderHit = new Rectangle(_sliderTrack.X-6, _sliderTrack.Y-10,
                                      _sliderTrack.Width+12, _sliderTrack.Height+20);
        if (freshClick && sliderHit.Contains(mouse.X, mouse.Y)) _sliderDragging = true;
        if (mouse.LeftButton == ButtonState.Released)            _sliderDragging = false;
        if (_sliderDragging)
        {
            _speed = Math.Clamp((mouse.X - _sliderTrack.X) / (float)_sliderTrack.Width, 0f, 1f);
            _prevMouse = mouse;
            return;
        }

        if (freshClick)
        {
            // Run / Stop
            if (_runBtn.Contains(mouse.X, mouse.Y))
            {
                if (_solver.IsRunning)
                    _solver.Stop();
                else
                    _solver.TryStart(_grid, _gridSize);
                _prevMouse = mouse;
                return;
            }

            // Reset — clears run state, keeps walls/start/end
            if (_resetBtn.Contains(mouse.X, mouse.Y))
            {
                _solver.ResetRun(_grid, _gridSize);
                _prevMouse = mouse;
                return;
            }

            // Grid size
            if (_sizeMinusBtn.Contains(mouse.X, mouse.Y) && _gridSize > GridSizeMin)
            {
                _gridSize -= GridSizeStep;
                ReinitGrid();
                RebuildControls();
                _prevMouse = mouse;
                return;
            }
            if (_sizePlusBtn.Contains(mouse.X, mouse.Y) && _gridSize < GridSizeMax)
            {
                _gridSize += GridSizeStep;
                ReinitGrid();
                RebuildControls();
                _prevMouse = mouse;
                return;
            }

            // Edit-mode / Clear buttons
            foreach (var btn in _buttons)
            {
                if (!btn.Bounds.Contains(mouse.X, mouse.Y)) continue;

                if (btn.Mode.HasValue)
                {
                    _editMode = btn.Mode.Value;
                }
                else // Clear
                {
                    _solver.Stop();
                    for (int x = 0; x < _gridSize; x++)
                        for (int y = 0; y < _gridSize; y++)
                        {
                            _grid[x, y].State = CellState.Empty;
                            _grid[x, y].Reset();
                        }
                }
                _prevMouse = mouse;
                return;
            }
        }

        // Grid painting — blocked while solver is running
        if (!_solver.IsRunning && mouse.LeftButton == ButtonState.Pressed)
        {
            int cs = CellSize;
            int gx = mouse.X / cs;
            int gy = mouse.Y / cs;
            if (gx >= 0 && gx < _gridSize && gy >= 0 && gy < _gridSize)
            {
                var node = _grid[gx, gy];
                switch (_editMode)
                {
                    case EditMode.Wall:
                        if (node.State != CellState.Start && node.State != CellState.End)
                            node.State = CellState.Wall;
                        break;
                    case EditMode.Erase:
                        if (node.State != CellState.Start && node.State != CellState.End)
                            node.State = CellState.Empty;
                        break;
                    case EditMode.Start:
                        if (freshClick)
                        {
                            _solver.NotifyMarkerMoved();
                            for (int x = 0; x < _gridSize; x++)
                                for (int y = 0; y < _gridSize; y++)
                                    if (_grid[x, y].State == CellState.Start)
                                        _grid[x, y].State = CellState.Empty;
                            node.State = CellState.Start;
                        }
                        break;
                    case EditMode.End:
                        if (freshClick)
                        {
                            _solver.NotifyMarkerMoved();
                            for (int x = 0; x < _gridSize; x++)
                                for (int y = 0; y < _gridSize; y++)
                                    if (_grid[x, y].State == CellState.End)
                                        _grid[x, y].State = CellState.Empty;
                            node.State = CellState.End;
                        }
                        break;
                }
            }
        }

        _prevMouse = mouse;
        base.Update(gameTime);
    }

    // -------------------------------------------------------------------------

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(20, 20, 20));

        var mouse = Mouse.GetState();
        int sx = SidebarX;
        int wh = Window.ClientBounds.Height;
        int ww = Window.ClientBounds.Width;

        _spriteBatch.Begin();

        // Sidebar background
        DrawRect(new Rectangle(sx, 0, SidebarW, wh), new Color(25, 25, 25));

        // Grid cells
        int cs = CellSize;
        for (int x = 0; x < _gridSize; x++)
            for (int y = 0; y < _gridSize; y++)
            {
                DrawRect(new Rectangle(x*cs,   y*cs,   cs,   cs),   new Color(90, 90, 95));
                DrawRect(new Rectangle(x*cs+1, y*cs+1, cs-1, cs-1), GetCellColor(_grid[x, y].State));
            }

        // Keep Start/End markers visible while the solver runs over them
        if (_solver.StartNode != null)
        {
            int x = _solver.StartNode.X, y = _solver.StartNode.Y;
            DrawRect(new Rectangle(x*cs+1, y*cs+1, cs-1, cs-1), new Color(0, 200, 100));
        }
        if (_solver.EndNode != null)
        {
            int x = _solver.EndNode.X, y = _solver.EndNode.Y;
            DrawRect(new Rectangle(x*cs+1, y*cs+1, cs-1, cs-1), new Color(220, 50, 50));
        }

        // Edit-mode buttons
        foreach (var btn in _buttons)
        {
            bool isActive = btn.Mode.HasValue && btn.Mode.Value == _editMode;
            bool isHover  = btn.Bounds.Contains(mouse.X, mouse.Y);
            Color c = isActive ? new Color(40, 160, 80) :
                      isHover  ? new Color(60,  60, 70) :
                                 new Color(45,  45, 55);
            DrawRect(btn.Bounds, c);
            DrawCenteredString(btn.Label, btn.Bounds, Color.White);
        }

        // Speed
        DrawSidebarLabel("Speed", sx, 258);
        DrawRect(_sliderTrack, new Color(55, 55, 65));
        int fillW = (int)(_speed * _sliderTrack.Width);
        if (fillW > 0)
            DrawRect(new Rectangle(_sliderTrack.X, _sliderTrack.Y, fillW, _sliderTrack.Height),
                     new Color(80, 160, 240));
        DrawRect(new Rectangle(_sliderTrack.X + fillW - 5, _sliderTrack.Y - 7, 10, _sliderTrack.Height + 14),
                 new Color(200, 220, 255));
        var dimC = new Color(110, 110, 130);
        _spriteBatch.DrawString(_font, "Slow", new Vector2(sx+10, 302), dimC);
        float fastW = _font.MeasureString("Fast").X;
        _spriteBatch.DrawString(_font, "Fast", new Vector2(sx + SidebarW - 10 - fastW, 302), dimC);

        // Grid size
        DrawSidebarLabel("Grid Size", sx, 340);
        bool minusHover    = _sizeMinusBtn.Contains(mouse.X, mouse.Y);
        bool minusDisabled = _gridSize <= GridSizeMin;
        DrawRect(_sizeMinusBtn, minusDisabled ? new Color(35,35,40) : minusHover ? new Color(60,60,70) : new Color(45,45,55));
        DrawCenteredString("-", _sizeMinusBtn, minusDisabled ? new Color(70,70,80) : Color.White);
        bool plusHover    = _sizePlusBtn.Contains(mouse.X, mouse.Y);
        bool plusDisabled = _gridSize >= GridSizeMax;
        DrawRect(_sizePlusBtn, plusDisabled ? new Color(35,35,40) : plusHover ? new Color(60,60,70) : new Color(45,45,55));
        DrawCenteredString("+", _sizePlusBtn, plusDisabled ? new Color(70,70,80) : Color.White);
        var sizeBounds = new Rectangle(_sizeMinusBtn.Right, _sizeMinusBtn.Y,
                                       _sizePlusBtn.Left - _sizeMinusBtn.Right, _sizeMinusBtn.Height);
        DrawCenteredString($"{_gridSize}x{_gridSize}", sizeBounds, new Color(200, 200, 210));

        // Run / Stop button
        bool runHover = _runBtn.Contains(mouse.X, mouse.Y);
        Color runColor = _solver.IsRunning ? (runHover ? new Color(200, 70, 70) : new Color(170, 50, 50)) :
                                             (runHover ? new Color(60, 180, 100) : new Color(40, 140, 70));
        DrawRect(_runBtn, runColor);
        DrawCenteredString(_solver.IsRunning ? "Stop" : "Run", _runBtn, Color.White);

        // Reset button
        bool resetHover = _resetBtn.Contains(mouse.X, mouse.Y);
        DrawRect(_resetBtn, resetHover ? new Color(60, 60, 70) : new Color(45, 45, 55));
        DrawCenteredString("Reset", _resetBtn, Color.White);

        // Status text
        if (_solver.StatusText.Length > 0)
        {
            Color statusColor = _solver.Success == true  ? new Color(80,  220, 130) :
                                _solver.Success == false ? new Color(220,  80,  80) :
                                                           new Color(160, 160, 180);
            float tx = sx + (SidebarW - _font.MeasureString(_solver.StatusText).X) / 2f;
            _spriteBatch.DrawString(_font, _solver.StatusText, new Vector2(tx, 512), statusColor);
        }

        // Resize grip triangle
        var gripColor = new Color(70, 70, 85);
        const int GripSize = 16;
        for (int i = 1; i <= GripSize; i++)
            DrawRect(new Rectangle(ww - i, wh - GripSize + i - 1, i, 1), gripColor);

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    // -------------------------------------------------------------------------

    private void DrawSidebarLabel(string text, int sidebarX, int y)
    {
        float x = sidebarX + (SidebarW - _font.MeasureString(text).X) / 2f;
        _spriteBatch.DrawString(_font, text, new Vector2(x, y), new Color(140, 140, 160));
    }

    private void DrawCenteredString(string text, Rectangle bounds, Color color)
    {
        var size = _font.MeasureString(text);
        _spriteBatch.DrawString(_font, text,
            new Vector2(bounds.X + (bounds.Width  - size.X) / 2f,
                        bounds.Y + (bounds.Height - size.Y) / 2f), color);
    }

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch.Draw(_pixel, rect, color);

    private static Color GetCellColor(CellState state) => state switch
    {
        CellState.Empty  => new Color(58,  58,  65),
        CellState.Wall   => new Color(30,  30,  30),
        CellState.Start  => new Color(0,   200, 100),
        CellState.End    => new Color(220,  50,  50),
        CellState.Open   => new Color(50,  150, 230),
        CellState.Closed => new Color(100, 100, 180),
        CellState.Path   => new Color(255, 220,  50),
        _                => new Color(40,   40,  40),
    };

    // -------------------------------------------------------------------------
    // Manages A* solver lifecycle and stepping.
    // -------------------------------------------------------------------------
    private sealed class SolverController
    {
        public enum RunState { Idle, Running, Finished }

        public RunState State      { get; private set; } = RunState.Idle;
        public string   StatusText { get; private set; } = "";
        public bool?    Success    { get; private set; }   // null while idle/running

        public bool IsRunning => State == RunState.Running;

        public Node StartNode => _startNode;
        public Node EndNode   => _endNode;

        private AStarSolver _astar;
        private Node        _startNode;
        private Node        _endNode;
        private double      _accumulator;

        public bool TryStart(Node[,] grid, int size)
        {
            ResetRun(grid, size); // clear any previous run artefacts first

            _startNode = _endNode = null;
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    if (grid[x, y].State == CellState.Start) _startNode = grid[x, y];
                    if (grid[x, y].State == CellState.End)   _endNode   = grid[x, y];
                }

            if (_startNode == null || _endNode == null) return false;

            _astar       = new AStarSolver(grid, _startNode, _endNode);
            _accumulator = 0;
            State        = RunState.Running;
            StatusText   = "Running...";
            Success      = null;
            return true;
        }

        public void Stop()
        {
            State      = RunState.Idle;
            StatusText = "";
            Success    = null;
            _astar     = null;
        }

        // Clears Open/Closed/Path cells, leaving Wall/Start/End intact.
        // Only the Start node needs explicit restoration because the algorithm
        // immediately overwrites it (Start → Open → Closed); End is never modified.
        public void ResetRun(Node[,] grid, int size)
        {
            var savedStart = _startNode;
            Stop();
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    grid[x, y].Reset();
            if (savedStart != null) savedStart.State = CellState.Start;
        }

        // Call this whenever the user repositions the Start or End marker so
        // stale node references don't get wrongly restored on the next ResetRun.
        public void NotifyMarkerMoved()
        {
            _startNode = null;
            _endNode   = null;
        }

        public void Update(double elapsedSecs, float speed)
        {
            if (State != RunState.Running) return;

            // speed 0→1 maps to 1→1000 steps/sec (logarithmic)
            double stepsPerSec = Math.Pow(10.0, 1.0 + speed * 2.0);
            _accumulator += elapsedSecs;
            double interval = 1.0 / stepsPerSec;

            while (_accumulator >= interval)
            {
                _accumulator -= interval;
                switch (_astar.Step())
                {
                    case StepResult.PathFound:
                        State      = RunState.Finished;
                        StatusText = $"Found: {_astar.Iterations} steps";
                        Success    = true;
                        // Restore start/end colours which the solver overwrites
                        _startNode.State = CellState.Start;
                        _endNode.State   = CellState.End;
                        return;
                    case StepResult.NoPath:
                        State      = RunState.Finished;
                        StatusText = "No path!";
                        Success    = false;
                        return;
                }
            }
            _accumulator = Math.Min(_accumulator, interval * 5);
        }

    }

    // -------------------------------------------------------------------------
    // Restricts resize to the bottom-right corner only.
    // -------------------------------------------------------------------------
    private sealed class CornerResizeConstrainer : System.Windows.Forms.NativeWindow
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int HTCLIENT     = 1;

        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST)
            {
                int hit = m.Result.ToInt32();
                // 10–16: all resize edges except HTBOTTOMRIGHT (17) → treat as client
                if (hit >= 10 && hit <= 16)
                    m.Result = new IntPtr(HTCLIENT);
            }
        }
    }
}
