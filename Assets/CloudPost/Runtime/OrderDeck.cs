using System;

namespace CK.CloudPost
{
    // Shuffle the pages and each page's inventory separately. Every trip through
    // the warehouse takes the next unused item from each bin of sixteen.
    public sealed class OrderDeck
    {
        readonly Random random;
        readonly int[] pages = new int[Cargo.Pages], items = new int[Cargo.Count];
        int cursor = Cargo.Count;

        public OrderDeck(int seed)
        {
            random = new Random(seed);
            for (int i=0; i<pages.Length; i++) pages[i]=i;
            for (int i=0; i<items.Length; i++) items[i]=i;
        }

        void SwapRandom(int[] values, int index, int exclusiveEnd)
        {
            int j=random.Next(index,exclusiveEnd);
            (values[index],values[j])=(values[j],values[index]);
        }

        public int Draw()
        {
            int step=cursor%Cargo.Pages;
            if (step==0)
            {
                if (cursor==Cargo.Count)
                {
                    cursor=0;
                    for (int i=0;i<items.Length;i++)
                        SwapRandom(items,i,(i/Cargo.PageSize+1)*Cargo.PageSize);
                }
                // Keep the preceding five pages out of the first five positions.
                // Even two adjacent orders straddling a shuffle have six distinct pages.
                for (int i=0;i<pages.Length;i++)
                    SwapRandom(pages,i,i<5 ? pages.Length-5 : pages.Length);
            }
            int offset=cursor++/Cargo.Pages;
            return items[pages[step]*Cargo.PageSize+offset];
        }
    }
}
