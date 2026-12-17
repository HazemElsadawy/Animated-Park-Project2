

using System.Globalization;
using ImGuiNET;
using Vector2 = System.Numerics.Vector2;

namespace Animated_Park_Project.Core
{
    /// <summary>
    /// لوحة التحكم على يمين النافذة. تحتفظ بحالة الواجهة فقط (تشغيل/سرعة/إظهار)،
    /// ولا تعرف شيئاً عن هندسة أي عنصر في المشهد: ParkWindow هو من يطبّق هذه القيم.
    /// القيم الافتراضية = سلوك المشهد الأصلي تماماً.
    ///
    /// المسؤولية هنا: التخطيط والربط بالحالة فقط. الرسم والتفاعل للعناصر المفردة في
    /// ToggleSwitch / Slider / Button، والألوان والخطوط في UiTheme (ImGuiController.cs).
    /// التخطيط متجاوب: عرض اللوحة يتبع النافذة، وبطاقات الحركة تضع المنزلق بجانب الاسم
    /// (كما في المرجع) عندما يتسع العرض وإلا تضعه تحته، والمحتوى يُمرَّر عند قصر الارتفاع.
    /// </summary>
    public sealed class ControlPanel
    {
        // ---------------------------------------------------------------- الحالة (كما كانت)
        public bool IsNight;
        public bool PauseAll;

        /// <summary>كتم الصوت (الموسيقى + المؤثرات). ParkWindow يطبّقه على AudioManager.</summary>
        public bool AudioMuted;

        public bool PlayWheel = true, PlayClouds = true, PlayFlag = true,
                    PlayBalloons = true, PlayCarousel = true, PlayLights = true, PlayFireworks = true;

        // مضاعف سرعة: 1 = السرعة الأصلية
        public float SpeedWheel = 1f, SpeedClouds = 1f, SpeedFlag = 1f,
                     SpeedBalloons = 1f, SpeedCarousel = 1f, SpeedLights = 1f, SpeedFireworks = 1f;

        public bool ShowWheel = true, ShowClouds = true, ShowFlag = true,
                    ShowBalloons = true, ShowCarousel = true, ShowLights = true, ShowFireworks = true;

        // طلبات تُنفَّذ في ParkWindow ثم تُصفَّر
        public bool ResetAnimationsRequested;
        public bool ResetAllRequested;

        /// <summary>إظهار/إخفاء اللوحة (F1). عند الإخفاء يأخذ المشهد كامل النافذة.</summary>
        public bool Visible = true;

        /// <summary>عرض اللوحة الحالي (يتبع حجم النافذة بين الحد الأدنى والأقصى).</summary>
        public float Width => _width;

        public float CurrentWidth => Visible ? _width : 0f;

        /// <summary>عدد الحركات المفعّلة من أصل 7 (يُحسب من الحالة الفعلية دائماً).</summary>
        public int ActiveCount =>
            (PlayWheel ? 1 : 0) + (PlayClouds ? 1 : 0) + (PlayFlag ? 1 : 0) + (PlayBalloons ? 1 : 0) +
            (PlayCarousel ? 1 : 0) + (PlayLights ? 1 : 0) + (PlayFireworks ? 1 : 0);

        // ---------------------------------------------------------------- مكوّنات الواجهة (تُنشأ مرة واحدة)
        private const int AnimCount = 7;
        private const float SpeedMin = 0f, SpeedMax = 3f;
        private const float SubPad = 10f, CardGap = 6f;

        private static readonly string[] ShortcutItems =
        {
            "Space: Pause Wheel", "Up/Down: Wheel Speed", "R: Reset",
            "D: Night", "M: Mute", "F1: Hide panel", "Esc: Quit",
        };

        private readonly ToggleSwitch _nightToggle = new();
        private readonly ToggleSwitch _pauseToggle = new();
        private readonly ToggleSwitch _muteToggle = new();
        private readonly ToggleSwitch[] _animToggles = new ToggleSwitch[AnimCount];
        private readonly ToggleSwitch[] _visToggles = new ToggleSwitch[AnimCount];
        private readonly Slider[] _sliders = new Slider[AnimCount];
        private readonly Button _resetAnimButton;
        private readonly Button _resetAllButton;

        private float _width = 420f;
        private bool _sectionOpen = true;
        private ImDrawListPtr _dl;
        private Vector2 _mouse;

        // تخطيط بطاقات الحركة (يُحسب كل إطار من العرض المتاح)
        private bool _wide;
        private float _cardH;
        private float _sliderRelX0, _sliderRelX1;

        private string _activeText = "";
        private int _activeKey = -1;

        public ControlPanel()
        {
            for (int i = 0; i < AnimCount; i++)
            {
                _animToggles[i] = new ToggleSwitch();
                _visToggles[i] = new ToggleSwitch();
                _sliders[i] = new Slider(SpeedMin, SpeedMax, 1f);
            }

            _resetAnimButton = new Button("Reset animation (R)", ButtonStyle.Primary, PaintResetIcon);
            _resetAllButton = new Button("Reset all controls", ButtonStyle.Danger, PaintWarningIcon);
        }

        private enum IconKind
        {
            Wheel, Cloud, Flag, Balloon, Carousel, Bulb, Fireworks,
            Moon, Pause, Eye, Reset, Warning, Keyboard, Coaster, Speaker, SpeakerMuted,
        }

        // ================================================================ الإطار الرئيسي
        public void Draw(int framebufferWidth, int framebufferHeight)
        {
            if (!Visible)
                return;

            // عرض متجاوب: ~38% من النافذة ضمن حدود معقولة (ParkWindow يقرأ CurrentWidth لمنفذ المشهد)
            _width = Math.Clamp(framebufferWidth * 0.38f, UiTheme.MinPanelWidth, UiTheme.MaxPanelWidth);

            ImGui.SetNextWindowPos(new Vector2(framebufferWidth - _width, 0f));
            ImGui.SetNextWindowSize(new Vector2(_width, framebufferHeight));

            const ImGuiWindowFlags flags = ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize |
                                           ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar |
                                           ImGuiWindowFlags.NoSavedSettings;

            // الألوان والحشوات والتدوير تأتي من الثيم العام (ImGuiController.ApplyTheme)
            if (ImGui.Begin("Control Panel", flags))
            {
                DrawFrameGlow();
                DrawContents();
            }
            ImGui.End();
        }

        // إطار أزرق مضيء حول اللوحة (كما في المرجع). يُرسم فوق كل شيء ولا يتأثر بالتمرير.
        private static void DrawFrameGlow()
        {
            Vector2 wp = ImGui.GetWindowPos();
            Vector2 ws = ImGui.GetWindowSize();
            ImDrawListPtr fg = ImGui.GetForegroundDrawList();
            fg.AddRect(new Vector2(wp.X + 5f, wp.Y + 5f), new Vector2(wp.X + ws.X - 5f, wp.Y + ws.Y - 5f),
                UiTheme.WithAlpha(UiTheme.Accent, 38), 16f);
            fg.AddRect(new Vector2(wp.X + 6f, wp.Y + 6f), new Vector2(wp.X + ws.X - 6f, wp.Y + ws.Y - 6f),
                UiTheme.WithAlpha(UiTheme.Accent, 110), 15f);
        }

        private void DrawContents()
        {
            _dl = ImGui.GetWindowDrawList();
            _mouse = ImGui.GetIO().MousePos;

            Vector2 origin = ImGui.GetCursorScreenPos();
            float w = ImGui.GetContentRegionAvail().X;
            ComputeAnimCardLayout(w);

            const float sectionGap = 14f;
            float y = 0f;

            y += DrawHeader(new Vector2(origin.X, origin.Y + y), w);
            y += DrawGlobalCard(new Vector2(origin.X, origin.Y + y), w) + sectionGap;
            y += DrawAttractionsCard(new Vector2(origin.X, origin.Y + y), w) + sectionGap;
            y += DrawVisibilityCard(new Vector2(origin.X, origin.Y + y), w) + sectionGap;
            y += DrawFooterButtons(new Vector2(origin.X, origin.Y + y), w) + sectionGap;
            y += DrawShortcutsCard(new Vector2(origin.X, origin.Y + y), w);

            // يحدد امتداد التمرير. يجب أن يكون آخر استدعاء يغيّر المؤشر.
            ImGui.SetCursorScreenPos(origin);
            ImGui.Dummy(new Vector2(w, y));
        }

        // يقرر هل يتسع السطر الواحد (أيقونة | اسم+سرعة | منزلق | مفتاح) كما في المرجع، أم نضع المنزلق في سطر ثانٍ
        private void ComputeAnimCardLayout(float w)
        {
            float cardW = w - UiTheme.Inner * 2f - SubPad * 2f;
            float nameW = UiTheme.TextWidth(UiTheme.Body, "Festival lights (night)");
            float x0 = 58f + nameW + 18f;
            float x1 = cardW - 14f - UiTheme.ToggleW - 20f;

            _wide = x1 - x0 >= 110f;
            _cardH = _wide ? UiTheme.AnimCardWideH : UiTheme.AnimCardCompactH;
            _sliderRelX0 = x0;
            _sliderRelX1 = x1;
        }

        // ================================================================ الأقسام
        private float DrawHeader(Vector2 p, float w)
        {
            const float h = 56f;
            DrawIcon(_dl, IconKind.Wheel, new Vector2(p.X + 20f, p.Y + h * 0.5f), 17f, UiTheme.Bg);
            UiTheme.DrawText(_dl, UiTheme.Title, UiTheme.TitleSize,
                new Vector2(p.X + 52f, p.Y + h * 0.5f - UiTheme.FontPx(UiTheme.TitleSize) * 0.5f), UiTheme.Text, "Animated Park - Controls");

            const string hint = "F1 to Hide";
            float hw = ImGui.CalcTextSize(hint).X;
            _dl.AddText(new Vector2(p.X + w - hw, p.Y + h * 0.5f - ImGui.GetFontSize() * 0.5f), UiTheme.TextDim, hint);

            float lineY = p.Y + h + 6f;
            _dl.AddLine(new Vector2(p.X - UiTheme.Pad, lineY), new Vector2(p.X + w + UiTheme.Pad, lineY), UiTheme.Separator, 1f);
            return h + 22f;
        }

        private float DrawGlobalCard(Vector2 p, float w)
        {
            float h = UiTheme.Inner * 2f + UiTheme.GlobalRowH * 3f + UiTheme.Gap * 2f;
            DrawCard(p, w, h, UiTheme.Card, UiTheme.CardBorder, UiTheme.CardRound);

            float x = p.X + UiTheme.Inner, rw = w - UiTheme.Inner * 2f;
            float y = p.Y + UiTheme.Inner;
            float rowStep = UiTheme.GlobalRowH + UiTheme.Gap;

            ImGui.PushID(100);
            ToggleRow(_nightToggle, IconKind.Moon, "Night mode (D)", ref IsNight, new Vector2(x, y), rw);
            ImGui.PopID();

            ImGui.PushID(101);
            ToggleRow(_pauseToggle, IconKind.Pause, "Pause everything", ref PauseAll,
                new Vector2(x, y + rowStep), rw);
            ImGui.PopID();

            ImGui.PushID(102);
            ToggleRow(_muteToggle,
                AudioMuted ? IconKind.SpeakerMuted : IconKind.Speaker,
                AudioMuted ? "Unmute audio (M)" : "Mute audio (M)",
                ref AudioMuted, new Vector2(x, y + rowStep * 2f), rw);
            ImGui.PopID();
            return h;
        }

        private float DrawAttractionsCard(Vector2 p, float w)
        {
            const float headerH = 44f, subHeaderH = 44f;
            float cardsH = AnimCount * _cardH + (AnimCount - 1) * CardGap;
            float subH = SubPad + subHeaderH + cardsH + SubPad;

            float h = UiTheme.Inner + headerH + UiTheme.Inner;
            if (_sectionOpen)
                h += 6f + subH;

            DrawCard(p, w, h, UiTheme.Card, UiTheme.CardBorder, UiTheme.CardRound);

            float x = p.X + UiTheme.Inner, iw = w - UiTheme.Inner * 2f;
            float y = p.Y + UiTheme.Inner;

            // ---- رأس القسم القابل للطي (كامل العرض قابل للنقر)
            ImGui.PushID(200);
            ImGui.SetCursorScreenPos(new Vector2(p.X, p.Y));
            if (ImGui.InvisibleButton("##section", new Vector2(w, UiTheme.Inner + headerH)))
                _sectionOpen = !_sectionOpen;
            bool headHover = ImGui.IsItemHovered();
            ImGui.PopID();

            SectionTitle(IconKind.Carousel, "Attractions & Elements", x, y, headerH, 15f);
            DrawChevron(_dl, new Vector2(x + iw - 10f, y + headerH * 0.5f), _sectionOpen,
                headHover ? UiTheme.Text : UiTheme.TextDim);

            if (!_sectionOpen)
                return h;

            y += headerH + 6f;

            // ---- البطاقة الفرعية: Animation & Speed + عدّاد Active
            DrawCard(new Vector2(x, y), iw, subH, UiTheme.SubCard, UiTheme.Separator, UiTheme.RowRound + 2f);
            float sx = x + SubPad, siw = iw - SubPad * 2f;
            float sy = y + SubPad;

            SectionTitle(IconKind.Coaster, "Animation & Speed", sx + 2f, sy, subHeaderH, 12f);

            int active = ActiveCount;
            if (active != _activeKey)
            {
                _activeKey = active;
                _activeText = "Active: " + active.ToString(CultureInfo.InvariantCulture) + "/" +
                              AnimCount.ToString(CultureInfo.InvariantCulture);
            }
            float aw = UiTheme.TextWidth(UiTheme.Header, _activeText);
            UiTheme.DrawText(_dl, UiTheme.Header, UiTheme.HeaderSize,
                new Vector2(sx + siw - aw - 4f, sy + subHeaderH * 0.5f - UiTheme.FontPx(UiTheme.HeaderSize) * 0.5f),
                active > 0 ? UiTheme.On : UiTheme.TextDim, _activeText);
            sy += subHeaderH;

            // ---- بطاقات الحركة السبع (كل بطاقة تكتب في حقول التشغيل والسرعة الخاصة بها)
            float step = _cardH + CardGap;
            AnimCard(0, IconKind.Wheel, "Ferris wheel (Space)", ref PlayWheel, ref SpeedWheel, new Vector2(sx, sy + step * 0), siw);
            AnimCard(1, IconKind.Cloud, "Clouds", ref PlayClouds, ref SpeedClouds, new Vector2(sx, sy + step * 1), siw);
            AnimCard(2, IconKind.Flag, "Flag", ref PlayFlag, ref SpeedFlag, new Vector2(sx, sy + step * 2), siw);
            AnimCard(3, IconKind.Balloon, "Balloons", ref PlayBalloons, ref SpeedBalloons, new Vector2(sx, sy + step * 3), siw);
            AnimCard(4, IconKind.Carousel, "Carousel", ref PlayCarousel, ref SpeedCarousel, new Vector2(sx, sy + step * 4), siw);
            AnimCard(5, IconKind.Bulb, "Festival lights (night)", ref PlayLights, ref SpeedLights, new Vector2(sx, sy + step * 5), siw);
            AnimCard(6, IconKind.Fireworks, "Fireworks (night)", ref PlayFireworks, ref SpeedFireworks, new Vector2(sx, sy + step * 6), siw);

            return h;
        }

        private float DrawVisibilityCard(Vector2 p, float w)
        {
            const float titleH = 42f, cellH = 48f;
            float h = UiTheme.Inner + titleH + cellH * 2f + UiTheme.Gap + UiTheme.Inner;
            DrawCard(p, w, h, UiTheme.Card, UiTheme.CardBorder, UiTheme.CardRound);

            float x = p.X + UiTheme.Inner, iw = w - UiTheme.Inner * 2f;
            float y = p.Y + UiTheme.Inner;

            SectionTitle(IconKind.Eye, "Visibility", x, y, titleH, 13f);
            y += titleH;

            float cellW = (iw - UiTheme.Gap * 3f) / 4f;
            float cs = cellW + UiTheme.Gap;
            VisCell(0, IconKind.Wheel, ref ShowWheel, new Vector2(x + cs * 0, y), cellW, cellH);
            VisCell(1, IconKind.Cloud, ref ShowClouds, new Vector2(x + cs * 1, y), cellW, cellH);
            VisCell(2, IconKind.Flag, ref ShowFlag, new Vector2(x + cs * 2, y), cellW, cellH);
            VisCell(3, IconKind.Balloon, ref ShowBalloons, new Vector2(x + cs * 3, y), cellW, cellH);
            y += cellH + UiTheme.Gap;
            VisCell(4, IconKind.Carousel, ref ShowCarousel, new Vector2(x + cs * 0, y), cellW, cellH);
            VisCell(5, IconKind.Bulb, ref ShowLights, new Vector2(x + cs * 1, y), cellW, cellH);
            VisCell(6, IconKind.Fireworks, ref ShowFireworks, new Vector2(x + cs * 2, y), cellW, cellH);
            return h;
        }

        private float DrawFooterButtons(Vector2 p, float w)
        {
            const float bh = 58f, gap = 12f;

            ImGui.PushID(300);
            if (_resetAnimButton.Draw(_dl, p, new Vector2(w, bh)))
                ResetAnimationsRequested = true;
            ImGui.PopID();

            ImGui.PushID(301);
            if (_resetAllButton.Draw(_dl, new Vector2(p.X, p.Y + bh + gap), new Vector2(w, bh)))
                ResetAllRequested = true;
            ImGui.PopID();

            return bh * 2f + gap;
        }

        private float DrawShortcutsCard(Vector2 p, float w)
        {
            const float titleH = 38f;
            float lineH = ImGui.GetFontSize() + 8f;
            float textW = w - UiTheme.Inner * 2f;
            int lines = LayoutShortcuts(default, textW, lineH, false);

            float h = UiTheme.Inner + titleH + lines * lineH + UiTheme.Inner;
            DrawCard(p, w, h, UiTheme.Card, UiTheme.CardBorder, UiTheme.CardRound);

            float x = p.X + UiTheme.Inner, y = p.Y + UiTheme.Inner;
            SectionTitle(IconKind.Keyboard, "Keyboard Shortcuts", x, y, titleH, 13f);
            LayoutShortcuts(new Vector2(x, y + titleH), textW, lineH, true);
            return h;
        }

        // يوزّع الاختصارات على أسطر حسب العرض (فاصل |) ويعيد عدد الأسطر؛ draw=false للقياس فقط
        private int LayoutShortcuts(Vector2 origin, float width, float lineH, bool draw)
        {
            float sepW = ImGui.CalcTextSize("|").X + 18f;
            float x = 0f;
            int line = 0;
            for (int i = 0; i < ShortcutItems.Length; i++)
            {
                string item = ShortcutItems[i];
                float tw = ImGui.CalcTextSize(item).X;

                if (x > 0f && x + sepW + tw > width)
                {
                    line++;
                    x = 0f;
                }
                else if (x > 0f)
                {
                    if (draw)
                        _dl.AddText(new Vector2(origin.X + x + 9f, origin.Y + line * lineH), UiTheme.RowBorderHover, "|");
                    x += sepW;
                }

                if (draw)
                    _dl.AddText(new Vector2(origin.X + x, origin.Y + line * lineH), UiTheme.TextDim, item);
                x += tw;
            }
            return line + 1;
        }

        // ================================================================ مكوّنات التخطيط
        private void DrawCard(Vector2 p, float w, float h, uint bg, uint border, float rounding)
        {
            var max = new Vector2(p.X + w, p.Y + h);
            _dl.AddRectFilled(p, max, bg, rounding);
            _dl.AddRect(p, max, border, rounding);
        }

        private bool Hit(Vector2 p, float w, float h) =>
            _mouse.X >= p.X && _mouse.X < p.X + w && _mouse.Y >= p.Y && _mouse.Y < p.Y + h;

        /// <summary>عنوان قسم موحّد: أيقونة + نص عريض كبير، متمركز عمودياً في ارتفاع rowH.</summary>
        private void SectionTitle(IconKind icon, string text, float x, float y, float rowH, float iconRadius)
        {
            DrawIcon(_dl, icon, new Vector2(x + 16f, y + rowH * 0.5f), iconRadius, UiTheme.Card);
            UiTheme.DrawText(_dl, UiTheme.Header, UiTheme.HeaderSize,
                new Vector2(x + 42f, y + rowH * 0.5f - UiTheme.FontPx(UiTheme.HeaderSize) * 0.5f), UiTheme.Text, text);
        }

        /// <summary>صف عام: بلاطة أيقونة + نص + ToggleSwitch (الليل / إيقاف الكل).</summary>
        private void ToggleRow(ToggleSwitch toggle, IconKind icon, string label, ref bool value, Vector2 p, float w)
        {
            float h = UiTheme.GlobalRowH;
            DrawCard(p, w, h, UiTheme.Row, Hit(p, w, h) ? UiTheme.RowBorderHover : UiTheme.RowBorder, UiTheme.RowRound);

            float cy = p.Y + h * 0.5f;
            _dl.AddRectFilled(new Vector2(p.X + 8f, cy - 18f), new Vector2(p.X + 44f, cy + 18f), UiTheme.IconTile, 9f);
            DrawIcon(_dl, icon, new Vector2(p.X + 26f, cy), 11f, UiTheme.IconTile);
            _dl.AddText(new Vector2(p.X + 58f, cy - ImGui.GetFontSize() * 0.5f), UiTheme.Text, label);

            toggle.Draw(_dl, new Vector2(p.X + w - 16f - UiTheme.ToggleW, cy - UiTheme.ToggleH * 0.5f),
                new Vector2(UiTheme.ToggleW, UiTheme.ToggleH), ref value);
        }

        /// <summary>
        /// بطاقة حركة: أيقونة، اسم، نص السرعة، Slider مستقل، وToggleSwitch.
        /// عريضة: [أيقونة | اسم/سرعة | منزلق | مفتاح] في صف واحد (المرجع). ضيّقة: المنزلق في صف ثانٍ.
        /// </summary>
        private void AnimCard(int idx, IconKind icon, string label, ref bool play, ref float speed, Vector2 p, float w)
        {
            float h = _cardH;
            ImGui.PushID(idx);

            DrawCard(p, w, h, UiTheme.Row, Hit(p, w, h) ? UiTheme.RowBorderHover : UiTheme.RowBorder, UiTheme.RowRound);

            float fs = ImGui.GetFontSize();
            Slider slider = _sliders[idx];
            uint nameCol = play ? UiTheme.Text : UiTheme.TextDim;
            float toggleX = p.X + w - 14f - UiTheme.ToggleW;

            if (_wide)
            {
                float cy = p.Y + h * 0.5f;
                DrawIcon(_dl, icon, new Vector2(p.X + 30f, cy), 14f, UiTheme.Row);
                _dl.AddText(new Vector2(p.X + 58f, cy - fs - 1f), nameCol, label);
                _dl.AddText(new Vector2(p.X + 58f, cy + 1f), UiTheme.TextDim, slider.FormatValue(speed));

                slider.Draw(_dl, p.X + _sliderRelX0, p.X + _sliderRelX1, cy, ref speed);
                _animToggles[idx].Draw(_dl, new Vector2(toggleX, cy - UiTheme.ToggleH * 0.5f),
                    new Vector2(UiTheme.ToggleW, UiTheme.ToggleH), ref play);
            }
            else
            {
                float row1 = p.Y + 28f;
                DrawIcon(_dl, icon, new Vector2(p.X + 30f, row1), 14f, UiTheme.Row);
                _dl.AddText(new Vector2(p.X + 58f, row1 - fs * 0.5f), nameCol, label);
                _animToggles[idx].Draw(_dl, new Vector2(toggleX, row1 - UiTheme.ToggleH * 0.5f),
                    new Vector2(UiTheme.ToggleW, UiTheme.ToggleH), ref play);

                float row2 = p.Y + h - 26f;
                _dl.AddText(new Vector2(p.X + 16f, row2 - fs * 0.5f), UiTheme.TextDim, slider.FormatValue(speed));
                float labelW = slider.MeasureLabelWidth() + 14f;
                slider.Draw(_dl, p.X + 16f + labelW, p.X + w - 16f, row2, ref speed);
            }

            ImGui.PopID();
        }

        /// <summary>خلية Visibility: أيقونة + ToggleSwitch مصغّر داخل بطاقة بحد.</summary>
        private void VisCell(int idx, IconKind icon, ref bool value, Vector2 p, float w, float h)
        {
            ImGui.PushID(400 + idx);
            DrawCard(p, w, h, UiTheme.Row, Hit(p, w, h) ? UiTheme.RowBorderHover : UiTheme.RowBorder, UiTheme.RowRound);

            float cy = p.Y + h * 0.5f;
            DrawIcon(_dl, icon, new Vector2(p.X + 20f, cy), 11f, UiTheme.Row);
            _visToggles[idx].Draw(_dl,
                new Vector2(p.X + w - 8f - UiTheme.MiniToggleW, cy - UiTheme.MiniToggleH * 0.5f),
                new Vector2(UiTheme.MiniToggleW, UiTheme.MiniToggleH), ref value);
            ImGui.PopID();
        }

        // ================================================================ الأيقونات (رسم متجهي بدل الإيموجي)
        private static void PaintResetIcon(ImDrawListPtr dl, Vector2 c, float r, uint bg) =>
            DrawIcon(dl, IconKind.Reset, c, r, bg);

        private static void PaintWarningIcon(ImDrawListPtr dl, Vector2 c, float r, uint bg) =>
            DrawIcon(dl, IconKind.Warning, c, r, bg);

        private static void DrawChevron(ImDrawListPtr dl, Vector2 c, bool open, uint col)
        {
            if (open)
            {
                dl.AddLine(new Vector2(c.X - 5f, c.Y - 2f), new Vector2(c.X, c.Y + 3f), col, 1.8f);
                dl.AddLine(new Vector2(c.X, c.Y + 3f), new Vector2(c.X + 5f, c.Y - 2f), col, 1.8f);
            }
            else
            {
                dl.AddLine(new Vector2(c.X - 2f, c.Y - 5f), new Vector2(c.X + 3f, c.Y), col, 1.8f);
                dl.AddLine(new Vector2(c.X + 3f, c.Y), new Vector2(c.X - 2f, c.Y + 5f), col, 1.8f);
            }
        }

        private static void DrawIcon(ImDrawListPtr dl, IconKind kind, Vector2 c, float r, uint cutout)
        {
            switch (kind)
            {
                case IconKind.Wheel:
                    {
                        uint col = UiTheme.Rgba(226, 100, 124);
                        dl.AddLine(new Vector2(c.X, c.Y), new Vector2(c.X - r * 0.7f, c.Y + r), col, 1.4f);
                        dl.AddLine(new Vector2(c.X, c.Y), new Vector2(c.X + r * 0.7f, c.Y + r), col, 1.4f);
                        dl.AddCircle(c, r * 0.85f, col, 20, 1.5f);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * MathF.PI * 0.25f;
                            var d = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r * 0.85f);
                            dl.AddLine(c - d, c + d, col, 1.1f);
                        }
                        dl.AddCircleFilled(c, r * 0.18f, UiTheme.Rgba(250, 204, 21), 8);
                        break;
                    }
                case IconKind.Cloud:
                    {
                        uint col = UiTheme.Rgba(236, 241, 249);
                        dl.AddCircleFilled(new Vector2(c.X - r * 0.4f, c.Y + r * 0.1f), r * 0.42f, col, 14);
                        dl.AddCircleFilled(new Vector2(c.X + r * 0.05f, c.Y - r * 0.2f), r * 0.55f, col, 16);
                        dl.AddCircleFilled(new Vector2(c.X + r * 0.5f, c.Y + r * 0.12f), r * 0.4f, col, 14);
                        dl.AddRectFilled(new Vector2(c.X - r * 0.4f, c.Y + r * 0.1f), new Vector2(c.X + r * 0.5f, c.Y + r * 0.52f), col);
                        break;
                    }
                case IconKind.Flag:
                    {
                        dl.AddTriangleFilled(new Vector2(c.X - r * 0.4f, c.Y - r * 0.8f), new Vector2(c.X + r * 0.9f, c.Y - r * 0.35f),
                            new Vector2(c.X - r * 0.4f, c.Y + r * 0.1f), UiTheme.Rgba(232, 62, 72));
                        dl.AddLine(new Vector2(c.X - r * 0.4f, c.Y - r * 0.9f), new Vector2(c.X - r * 0.4f, c.Y + r * 0.95f),
                            UiTheme.Rgba(200, 206, 218), 1.6f);
                        break;
                    }
                case IconKind.Balloon:
                    {
                        uint col = UiTheme.Rgba(240, 72, 82);
                        dl.AddLine(new Vector2(c.X, c.Y + r * 0.6f), new Vector2(c.X + r * 0.15f, c.Y + r), UiTheme.Rgba(200, 206, 218), 1.1f);
                        dl.AddCircleFilled(new Vector2(c.X, c.Y - r * 0.25f), r * 0.68f, col, 20);
                        dl.AddTriangleFilled(new Vector2(c.X, c.Y + r * 0.35f), new Vector2(c.X - r * 0.2f, c.Y + r * 0.7f),
                            new Vector2(c.X + r * 0.2f, c.Y + r * 0.7f), col);
                        break;
                    }
                case IconKind.Carousel:
                    {
                        dl.AddRectFilled(new Vector2(c.X - r * 0.85f, c.Y - r * 0.05f), new Vector2(c.X + r * 0.85f, c.Y + r * 0.85f),
                            UiTheme.Rgba(245, 190, 92), 2f);
                        dl.AddTriangleFilled(new Vector2(c.X, c.Y - r), new Vector2(c.X - r, c.Y), new Vector2(c.X + r, c.Y),
                            UiTheme.Rgba(232, 62, 72));
                        dl.AddLine(new Vector2(c.X - r * 0.35f, c.Y + r * 0.05f), new Vector2(c.X - r * 0.35f, c.Y + r * 0.85f), cutout, 1.3f);
                        dl.AddLine(new Vector2(c.X + r * 0.35f, c.Y + r * 0.05f), new Vector2(c.X + r * 0.35f, c.Y + r * 0.85f), cutout, 1.3f);
                        break;
                    }
                case IconKind.Bulb:
                    {
                        dl.AddCircleFilled(new Vector2(c.X, c.Y - r * 0.2f), r * 0.62f, UiTheme.Rgba(251, 211, 72), 18);
                        dl.AddRectFilled(new Vector2(c.X - r * 0.3f, c.Y + r * 0.35f), new Vector2(c.X + r * 0.3f, c.Y + r * 0.85f),
                            UiTheme.Rgba(160, 166, 178), 1.5f);
                        break;
                    }
                case IconKind.Fireworks:
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * MathF.PI * 0.25f;
                            var d = new Vector2(MathF.Cos(a), MathF.Sin(a));
                            dl.AddLine(c + d * (r * 0.28f), c + d * r,
                                (i & 1) == 0 ? UiTheme.Rgba(251, 146, 60) : UiTheme.Rgba(244, 114, 182), 1.5f);
                        }
                        dl.AddCircleFilled(c, r * 0.15f, UiTheme.Rgba(250, 204, 21), 8);
                        break;
                    }
                case IconKind.Moon:
                    {
                        dl.AddCircleFilled(c, r * 0.85f, UiTheme.Rgba(251, 211, 72), 20);
                        dl.AddCircleFilled(new Vector2(c.X + r * 0.45f, c.Y - r * 0.3f), r * 0.7f, cutout, 20);
                        break;
                    }
                case IconKind.Pause:
                    {
                        dl.AddRectFilled(new Vector2(c.X - r, c.Y - r), new Vector2(c.X + r, c.Y + r), UiTheme.Rgba(96, 140, 220), 3f);
                        dl.AddRectFilled(new Vector2(c.X - r * 0.45f, c.Y - r * 0.5f), new Vector2(c.X - r * 0.1f, c.Y + r * 0.5f), UiTheme.White);
                        dl.AddRectFilled(new Vector2(c.X + r * 0.1f, c.Y - r * 0.5f), new Vector2(c.X + r * 0.45f, c.Y + r * 0.5f), UiTheme.White);
                        break;
                    }
                case IconKind.Eye:
                    {
                        uint col = UiTheme.TextDim;
                        const int seg = 12;
                        Vector2 prevTop = new(c.X - r, c.Y), prevBot = prevTop;
                        for (int i = 1; i <= seg; i++)
                        {
                            float t = i / (float)seg;
                            float x = c.X - r + 2f * r * t;
                            float k = 1f - (2f * t - 1f) * (2f * t - 1f);
                            var top = new Vector2(x, c.Y - r * 0.6f * k);
                            var bot = new Vector2(x, c.Y + r * 0.6f * k);
                            dl.AddLine(prevTop, top, col, 1.4f);
                            dl.AddLine(prevBot, bot, col, 1.4f);
                            prevTop = top;
                            prevBot = bot;
                        }
                        dl.AddCircle(c, r * 0.28f, col, 12, 1.4f);
                        break;
                    }
                case IconKind.Reset:
                    {
                        DrawResetArrow(dl, c, r, UiTheme.White);
                        break;
                    }
                case IconKind.Warning:
                    {
                        uint col = UiTheme.White;
                        dl.AddTriangle(new Vector2(c.X, c.Y - r * 0.9f), new Vector2(c.X - r, c.Y + r * 0.8f),
                            new Vector2(c.X + r, c.Y + r * 0.8f), col, 1.5f);
                        dl.AddLine(new Vector2(c.X, c.Y - r * 0.3f), new Vector2(c.X, c.Y + r * 0.25f), col, 1.5f);
                        dl.AddCircleFilled(new Vector2(c.X, c.Y + r * 0.52f), 1.1f, col, 6);
                        break;
                    }
                case IconKind.Keyboard:
                    {
                        uint col = UiTheme.TextDim;
                        dl.AddRect(new Vector2(c.X - r, c.Y - r * 0.6f), new Vector2(c.X + r, c.Y + r * 0.6f), col, 2f);
                        for (int i = 0; i < 4; i++)
                            dl.AddRectFilled(new Vector2(c.X - r * 0.7f + i * r * 0.4f, c.Y - r * 0.3f),
                                new Vector2(c.X - r * 0.5f + i * r * 0.4f, c.Y - r * 0.1f), col);
                        dl.AddRectFilled(new Vector2(c.X - r * 0.5f, c.Y + r * 0.15f), new Vector2(c.X + r * 0.5f, c.Y + r * 0.35f), col);
                        break;
                    }
                case IconKind.Coaster:
                    {
                        uint col = UiTheme.Rgba(251, 146, 60);
                        Vector2 prev = new(c.X - r, c.Y + r * 0.7f);
                        const int seg = 12;
                        for (int i = 1; i <= seg; i++)
                        {
                            float t = i / (float)seg;
                            var pt = new Vector2(c.X - r + 2f * r * t,
                                c.Y + r * 0.2f - r * 0.75f * MathF.Sin(t * MathF.PI * 1.5f) * (1f - t * 0.2f));
                            dl.AddLine(prev, pt, col, 1.8f);
                            prev = pt;
                        }
                        dl.AddLine(new Vector2(c.X - r, c.Y + r * 0.9f), new Vector2(c.X + r, c.Y + r * 0.9f), col, 1.2f);
                        break;
                    }
                case IconKind.Speaker:
                case IconKind.SpeakerMuted:
                    {
                        bool muted = kind == IconKind.SpeakerMuted;
                        uint col = muted ? UiTheme.TextDim : UiTheme.Rgba(96, 140, 220);

                        // صندوق + مخروط السماعة
                        dl.AddRectFilled(new Vector2(c.X - r * 0.9f, c.Y - r * 0.3f),
                            new Vector2(c.X - r * 0.45f, c.Y + r * 0.3f), col);
                        dl.AddTriangleFilled(new Vector2(c.X - r * 0.45f, c.Y - r * 0.3f),
                            new Vector2(c.X + r * 0.15f, c.Y - r * 0.8f),
                            new Vector2(c.X + r * 0.15f, c.Y + r * 0.8f), col);
                        dl.AddTriangleFilled(new Vector2(c.X - r * 0.45f, c.Y - r * 0.3f),
                            new Vector2(c.X - r * 0.45f, c.Y + r * 0.3f),
                            new Vector2(c.X + r * 0.15f, c.Y + r * 0.8f), col);

                        if (!muted)
                        {
                            // موجتان صوتيتان بخطوط قصيرة
                            Vector2 o = new(c.X + r * 0.15f, c.Y);
                            for (int w = 0; w < 2; w++)
                            {
                                float rad = r * (0.55f + 0.4f * w);
                                Vector2 prev = o + new Vector2(MathF.Cos(-0.7f), MathF.Sin(-0.7f)) * rad;
                                for (int i = 1; i <= 6; i++)
                                {
                                    float a = -0.7f + 1.4f * (i / 6f);
                                    Vector2 pt = o + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad;
                                    dl.AddLine(prev, pt, col, 1.4f);
                                    prev = pt;
                                }
                            }
                        }
                        else
                        {
                            // علامة × حمراء
                            uint red = UiTheme.ButtonRed;
                            dl.AddLine(new Vector2(c.X + r * 0.35f, c.Y - r * 0.4f),
                                new Vector2(c.X + r * 0.95f, c.Y + r * 0.4f), red, 1.8f);
                            dl.AddLine(new Vector2(c.X + r * 0.35f, c.Y + r * 0.4f),
                                new Vector2(c.X + r * 0.95f, c.Y - r * 0.4f), red, 1.8f);
                        }
                        break;
                    }
            }
        }

        // قوس دائري بسهم (أيقونة إعادة الضبط) بخطوط بسيطة بدل API غير مضمون
        private static void DrawResetArrow(ImDrawListPtr dl, Vector2 c, float r, uint col)
        {
            const float a0 = 0.6f, a1 = 5.4f;
            const int seg = 20;
            float rad = r * 0.8f;
            Vector2 prev = c + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * rad;
            for (int i = 1; i <= seg; i++)
            {
                float a = a0 + (a1 - a0) * (i / (float)seg);
                Vector2 pt = c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rad;
                dl.AddLine(prev, pt, col, 1.7f);
                prev = pt;
            }
            var n = new Vector2(MathF.Cos(a1), MathF.Sin(a1));
            var tan = new Vector2(-n.Y, n.X);
            dl.AddTriangleFilled(prev + tan * (r * 0.6f), prev + n * (r * 0.45f), prev - n * (r * 0.45f), col);
        }

        // ================================================================ إعادة الضبط
        /// <summary>يعيد السرعات وحالات التشغيل إلى الأصل (الإظهار والليل لا يتغيران).</summary>
        public void RestoreAnimationDefaults()
        {
            SpeedWheel = SpeedClouds = SpeedFlag = SpeedBalloons = SpeedCarousel = SpeedLights = SpeedFireworks = 1f;
        }

        /// <summary>يعيد كل عناصر اللوحة إلى الوضع الأصلي (نهار، الكل يعمل ومرئي).</summary>
        public void RestoreAllDefaults()
        {
            RestoreAnimationDefaults();
            IsNight = false;
            PauseAll = false;
            AudioMuted = false;
            PlayWheel = PlayClouds = PlayFlag = PlayBalloons = PlayCarousel = PlayLights = PlayFireworks = true;
            ShowWheel = ShowClouds = ShowFlag = ShowBalloons = ShowCarousel = ShowLights = ShowFireworks = true;
        }
    }
}
