namespace TappyTale.GameEditor.Data
{
    /// <summary>
    /// Selects whether a level renders using its 3D prefabs or its 2D top-down prefabs
    /// while reading the exact same <see cref="LevelDefinition"/> grid data.
    /// </summary>
    public enum PresentationMode
    {
        Default3D = 0,
        TopDown2D = 1
    }
}
