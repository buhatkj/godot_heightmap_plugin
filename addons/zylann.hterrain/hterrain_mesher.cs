using Godot;
using System.Collections.Generic;

/// <summary>
/// Generates and caches terrain chunk meshes at various LOD levels and seam configurations.
/// </summary>
[Tool]
public partial class HTerrainMesher : GodotObject
{
    public const int SeamLeft   = 1;
    public const int SeamRight  = 2;
    public const int SeamBottom = 4;
    public const int SeamTop    = 8;
    public const int SeamConfigCount = 16;

    // [seams][lod] → Mesh
    private List<List<Mesh>> _meshCache = new();
    private int _chunkSizeX = 16;
    private int _chunkSizeY = 16;

    public void Configure(int chunkSizeX, int chunkSizeY, int lodCount)
    {
        if (chunkSizeX == _chunkSizeX && chunkSizeY == _chunkSizeY
            && _meshCache.Count == SeamConfigCount
            && (_meshCache.Count == 0 || _meshCache[0].Count == lodCount))
        {
            return;
        }

        _chunkSizeX = chunkSizeX;
        _chunkSizeY = chunkSizeY;

        _meshCache.Clear();
        for (int seams = 0; seams < SeamConfigCount; seams++)
        {
            var slot = new List<Mesh>(lodCount);
            for (int lod = 0; lod < lodCount; lod++)
            {
                slot.Add(MakeFlatChunk(_chunkSizeX, _chunkSizeY, 1 << lod, seams));
            }
            _meshCache.Add(slot);
        }
    }

    public Mesh GetChunk(int lod, int seams)
    {
        return _meshCache[seams][lod];
    }

    public static ArrayMesh MakeFlatChunk(int quadCountX, int quadCountY, int stride, int seams)
    {
        int vcount = (quadCountX + 1) * (quadCountY + 1);
        var positions = new Vector3[vcount];

        int i = 0;
        for (int y = 0; y <= quadCountY; y++)
        {
            for (int x = 0; x <= quadCountX; x++)
            {
                positions[i++] = new Vector3(x * stride, 0, y * stride);
            }
        }

        var indices = MakeIndices(quadCountX, quadCountY, seams);

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = positions;
        arrays[(int)Mesh.ArrayType.Index]  = indices;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    public static int[] MakeIndices(int chunkSizeX, int chunkSizeY, int seams)
    {
        var output = new List<int>();

        if (seams != 0)
        {
            // LOD seams require even chunk sizes
        }

        int regOriginX  = 0;
        int regOriginY  = 0;
        int regSizeX    = chunkSizeX;
        int regSizeY    = chunkSizeY;
        int regHstride  = 1;

        if ((seams & SeamLeft) != 0)   { regOriginX += 1; regSizeX  -= 1; regHstride += 1; }
        if ((seams & SeamBottom) != 0) { regOriginY += 1; regSizeY  -= 1; }
        if ((seams & SeamRight) != 0)  { regSizeX   -= 1; regHstride += 1; }
        if ((seams & SeamTop) != 0)    { regSizeY   -= 1; }

        // Regular triangles
        int ii = regOriginX + regOriginY * (chunkSizeX + 1);

        for (int y = 0; y < regSizeY; y++)
        {
            for (int x = 0; x < regSizeX; x++)
            {
                int i00 = ii;
                int i10 = ii + 1;
                int i01 = ii + chunkSizeX + 1;
                int i11 = i01 + 1;

                bool flip = (((x + regOriginX) + (y + regOriginY) % 2) % 2) != 0;

                if (flip)
                {
                    output.Add(i00); output.Add(i10); output.Add(i01);
                    output.Add(i10); output.Add(i11); output.Add(i01);
                }
                else
                {
                    output.Add(i00); output.Add(i11); output.Add(i01);
                    output.Add(i00); output.Add(i10); output.Add(i11);
                }
                ii++;
            }
            ii += regHstride;
        }

        // Left seam
        if ((seams & SeamLeft) != 0)
        {
            int idx = 0;
            int n   = chunkSizeY / 2;
            for (int j = 0; j < n; j++)
            {
                int i0 = idx;
                int i1 = idx + 1;
                int i3 = idx + chunkSizeX + 2;
                int i4 = idx + 2 * (chunkSizeX + 1);
                int i5 = i4 + 1;

                output.Add(i0); output.Add(i3); output.Add(i4);

                if (j != 0 || (seams & SeamBottom) == 0)
                { output.Add(i0); output.Add(i1); output.Add(i3); }

                if (j != n - 1 || (seams & SeamTop) == 0)
                { output.Add(i3); output.Add(i5); output.Add(i4); }

                idx = i4;
            }
        }

        // Right seam
        if ((seams & SeamRight) != 0)
        {
            int idx = chunkSizeX - 1;
            int n   = chunkSizeY / 2;
            for (int j = 0; j < n; j++)
            {
                int i0 = idx;
                int i1 = idx + 1;
                int i2 = idx + chunkSizeX + 1;
                int i4 = idx + 2 * (chunkSizeX + 1);
                int i5 = i4 + 1;

                output.Add(i1); output.Add(i5); output.Add(i2);

                if (j != 0 || (seams & SeamBottom) == 0)
                { output.Add(i0); output.Add(i1); output.Add(i2); }

                if (j != n - 1 || (seams & SeamTop) == 0)
                { output.Add(i2); output.Add(i5); output.Add(i4); }

                idx = i4;
            }
        }

        // Bottom seam
        if ((seams & SeamBottom) != 0)
        {
            int idx = 0;
            int n   = chunkSizeX / 2;
            for (int j = 0; j < n; j++)
            {
                int i0 = idx;
                int i2 = idx + 2;
                int i3 = idx + chunkSizeX + 1;
                int i4 = i3 + 1;
                int i5 = i4 + 1;

                output.Add(i0); output.Add(i2); output.Add(i4);

                if (j != 0 || (seams & SeamLeft) == 0)
                { output.Add(i0); output.Add(i4); output.Add(i3); }

                if (j != n - 1 || (seams & SeamRight) == 0)
                { output.Add(i2); output.Add(i5); output.Add(i4); }

                idx = i2;
            }
        }

        // Top seam
        if ((seams & SeamTop) != 0)
        {
            int idx = (chunkSizeY - 1) * (chunkSizeX + 1);
            int n   = chunkSizeX / 2;
            for (int j = 0; j < n; j++)
            {
                int i0 = idx;
                int i1 = idx + 1;
                int i2 = idx + 2;
                int i3 = idx + chunkSizeX + 1;
                int i5 = i3 + 2;

                output.Add(i3); output.Add(i1); output.Add(i5);

                if (j != 0 || (seams & SeamLeft) == 0)
                { output.Add(i0); output.Add(i1); output.Add(i3); }

                if (j != n - 1 || (seams & SeamRight) == 0)
                { output.Add(i1); output.Add(i2); output.Add(i5); }

                idx = i2;
            }
        }

        return output.ToArray();
    }

    public struct MeshSize
    {
        public int Vertices;
        public int Triangles;
    }

    public static MeshSize GetMeshSize(int width, int height)
    {
        return new MeshSize
        {
            Vertices  = width * height,
            Triangles = (width - 1) * (height - 1) * 2
        };
    }
}