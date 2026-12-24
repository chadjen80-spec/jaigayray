namespace Mercurialz
{
    /// <summary>Full-screen page of a menu scene (as opposed to a modal on top of it).</summary>
    public abstract class MenuScreen : UIScreen
    {
        public MenuSceneController Scene { get; set; }
    }
}
