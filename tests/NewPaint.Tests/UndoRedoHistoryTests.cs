using NewPaint.Model;

namespace NewPaint.Tests;

public class UndoRedoHistoryTests
{
    [Fact]
    public void Empty_history_cannot_undo_or_redo()
    {
        var history = new UndoRedoHistory<int>();

        Assert.False(history.CanUndo);
        Assert.False(history.CanRedo);
        Assert.False(history.TryUndo(1, out _));
        Assert.False(history.TryRedo(1, out _));
    }

    [Fact]
    public void Undo_then_redo_walks_states_in_order()
    {
        var history = new UndoRedoHistory<string>();
        var state = "a";

        history.Record(state); state = "b";
        history.Record(state); state = "c";

        Assert.True(history.TryUndo(state, out state));
        Assert.Equal("b", state);
        Assert.True(history.TryUndo(state, out state));
        Assert.Equal("a", state);
        Assert.False(history.CanUndo);

        Assert.True(history.TryRedo(state, out state));
        Assert.Equal("b", state);
        Assert.True(history.TryRedo(state, out state));
        Assert.Equal("c", state);
        Assert.False(history.CanRedo);
    }

    [Fact]
    public void Recording_after_undo_discards_redo_branch()
    {
        var history = new UndoRedoHistory<int>();
        history.Record(0);
        history.TryUndo(1, out _);
        Assert.True(history.CanRedo);

        history.Record(0);

        Assert.False(history.CanRedo);
    }

    [Fact]
    public void Capacity_drops_oldest_entries()
    {
        var history = new UndoRedoHistory<int>(capacity: 3);
        for (int i = 0; i < 10; i++)
            history.Record(i);

        Assert.Equal(3, history.UndoCount);
        history.TryUndo(10, out var s1);
        history.TryUndo(s1, out var s2);
        history.TryUndo(s2, out var s3);
        Assert.Equal((9, 8, 7), (s1, s2, s3));
        Assert.False(history.CanUndo);
    }
}
