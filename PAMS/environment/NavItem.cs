namespace PAMS.environment
{
    /// <summary>
    /// A side-menu entry. A Label that behaves like a button: it takes keyboard focus (Tab),
    /// Enter or Space activates it, and screen readers can press it.
    /// </summary>
    public class NavItem : Label
    {
        public NavItem()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Enter or Keys.Space || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        /// <summary>True when focus came from the keyboard, so a ring should be drawn.</summary>
        public bool ShowFocusRing => Focused && ShowFocusCues;

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override AccessibleObject CreateAccessibilityInstance() => new NavAccessible(this);

        private sealed class NavAccessible(NavItem owner) : ControlAccessibleObject(owner)
        {
            public override string DefaultAction => "Press";
            public override AccessibleRole Role => AccessibleRole.PushButton;
            public override void DoDefaultAction() => owner.OnClick(EventArgs.Empty);
        }
    }
}
