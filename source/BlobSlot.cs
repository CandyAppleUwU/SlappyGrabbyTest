using System;
using System.Collections.Generic;

namespace GrabbySlappy;

/// <summary>Keeps a drop on the same mesh when other drops merge or disappear.</summary>
internal readonly record struct BlobSlot(int First, int Bone) {
    // Splats have a different outline per bone. A landing can reuse its flying shape,
    // but must not displace a drop already drawn on this model.
    internal BlobSlot Landing => new(-1, Bone);

    internal static void Assign<T>(List<T> pieces, int first, Span<int> indices, Func<T, BlobSlot?> last) {
        indices.Fill(-1);
        var end = Math.Min(first + indices.Length, pieces.Count);
        for(var i = first; i < end; i++)
            if(last(pieces[i]) is { } slot && slot.First == first && indices[slot.Bone] < 0)
                indices[slot.Bone] = i;

        var free = 0;
        for(var i = first; i < end; i++) {
            if(last(pieces[i]) is { } slot) {
                if(indices[slot.Bone] == i) continue;
                if(indices[slot.Bone] < 0) {
                    indices[slot.Bone] = i;
                    continue;
                }
            }
            while(indices[free] >= 0) free++;
            indices[free] = i;
        }
    }
}
