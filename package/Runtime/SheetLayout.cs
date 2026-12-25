using System;
using static Tilekin.Connections;

namespace Tilekin
{
    // Rendering, overrides, animation and brush logic always use the original
    // 64 cell IDs. Only presentation and slicing use physical sheet positions.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class SheetLayout
    {
        public const int Rows = 8;
        public static readonly SheetLayout Hollow = new SheetLayout(false);
        public static readonly SheetLayout Compact = new SheetLayout(true);
        public readonly int Columns;
        readonly int[] slots, positions = new int[Cells];

        SheetLayout(bool compact)
        {
            Columns = compact ? 8 : 20;
            slots = new int[Rows * Columns];
            Array.Fill(slots,-1);
            Array.Fill(positions,-1);
            if (compact)
            {
                for (int k=0;k<Cells;k++) Place(k%8,k/8,k);
                return;
            }

            // A two-tile rim shows both the outer edge and the inward-facing
            // corners. The eight background variants surround the island.
            Shape(0,0,"#######","#######","##...##","##.#.##","##...##","#######","#######");
            int ground=Background;
            for(int y=2;y<5;y++) for(int x=2;x<5;x++)
                if(x!=3 || y!=3) Place(x,y,ground++);

            Shape(8,0,"###","#.#","###");
            Shape(13,0,".#.","###",".#.");

            // Four rotations of each three-way connection, grouped by how
            // many diagonals touch. The plus above covers the open cross.
            for(int turn=0;turn<4;turn++)
            {
                int Rotate(int bits) => ((bits<<(turn*2)) | (bits>>(8-turn*2))) & 255;
                int tee=W|S|E, cross=N|E|S|W;
                Join(8+turn,4,Rotate(tee|SE));
                Join(8+turn,5,Rotate(tee));
                Join(8+turn,6,Rotate(tee|SW));
                Join(13+turn,4,Rotate(cross|NE));
                Join(13+turn,5,Rotate(cross|NE|SE));
                if(turn<2) Join(13+turn,6,Rotate(cross|NE|SW));
            }
            for(int i=0;i<10;i++) Place(18+i%2,1+i/2,Filled+i);
            if(Array.IndexOf(positions,-1)>=0) throw new InvalidOperationException("Incomplete tile sheet.");
        }

        void Shape(int left,int top,params string[] rows)
        {
            for(int y=0;y<rows.Length;y++) for(int x=0;x<rows[y].Length;x++)
            {
                if(rows[y][x]!='#') continue;
                int mask=0;
                for(int i=0;i<8;i++)
                {
                    int u=x+Dx[i],v=y-Dy[i];
                    if((uint)v<rows.Length && (uint)u<rows[v].Length && rows[v][u]=='#') mask|=1<<i;
                }
                Join(left+x,top+y,mask);
            }
        }

        void Join(int x,int y,int mask) => Place(x,y,Index(mask,0,0,0));
        void Place(int x,int y,int id)
        {
            int slot=x+y*Columns;
            if(slots[slot]!=-1) throw new InvalidOperationException("Overlapping tile slots.");
            slots[slot]=id;
            // Repeated edges use one shared sprite in Unity.
            if(positions[id]<0) positions[id]=slot;
        }
        public int Cell(int x,int y) => (uint)x<Columns && (uint)y<Rows ? slots[x+y*Columns] : -1;
        public int Column(int id) => positions[id]%Columns;
        public int Row(int id) => positions[id]/Columns;

        public int[] Arrange(int[] source,int size)
        {
            if(source.Length!=Cells*size*size) throw new ArgumentException("Expected one logical frame.");
            if(Columns==8) return source;
            var result=new int[slots.Length*size*size];
            Array.Fill(result,-1);
            for(int i=0;i<slots.Length;i++)
            {
                int id=slots[i];
                if(id<0) continue;
                for(int y=0;y<size;y++)
                    Array.Copy(source,((id/8*size+y)*8+id%8)*size,
                        result,((i/Columns*size+y)*Columns+i%Columns)*size,size);
            }
            return result;
        }
    }
}
