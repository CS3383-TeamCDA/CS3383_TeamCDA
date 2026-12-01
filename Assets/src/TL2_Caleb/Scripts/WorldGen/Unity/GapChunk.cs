using EscapeThe90s.Contracts;

namespace EscapeThe90s.WorldGen
{
    public sealed class GapChunk : Chunk
    {
        public override void Populate(CoordinateChunkView view, WorldChunkData data, IWorldProfile profile, WorldArt art)
        {
            PopulateTerrain(view, data, profile, art, repeatFirstColumn: false);
        }

        public override ChunkKind Kind { get { return ChunkKind.Gap; } }
        protected override bool CanRenderColumn(StreetTerrain terrain, int worldX) { return !terrain.IsGap(worldX); }
    }
}
