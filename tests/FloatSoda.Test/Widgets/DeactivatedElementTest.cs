using FloatSoda.Elements;
using FloatSoda.Testing;
using FloatSoda.Widgets;
using FloatSoda.Widgets.Layout;

namespace FloatSoda.Test.Widgets;

public class DeactivatedElementTest
{
    private sealed record Child : StatefulWidget<Child>
    {
        public required Log Log { get; init; }

        public override State<Child> CreateState() => new ChildState();
    }

    private sealed class ChildState : State<Child>
    {
        public void Refresh() => SetState(() => { });

        public override void InitState() => Widget!.Log.State = this;

        public override void Dispose() => Widget!.Log.Disposed = true;

        public override Widget Build(IBuildContext context)
        {
            if (Widget!.Log.Disposed)
                Widget.Log.BuildsAfterDispose++;
            return new SizedBox();
        }
    }

    private sealed class Log
    {
        public ChildState? State;
        public bool Disposed;
        public int BuildsAfterDispose;
    }

    [Fact]
    public async Task BuildScope_再構築待ちの子が同じフレームで外れる_破棄後に再構築しない()
    {
        var log = new Log();
        using var tester = new WidgetTester();
        await tester.PumpWidget(new Center { Child = new Child { Log = log } });

        log.State!.Refresh();
        await tester.PumpWidget(new Center { Child = new SizedBox() });

        Assert.True(log.Disposed);
        Assert.Equal(0, log.BuildsAfterDispose);
    }

    [Fact]
    public async Task MarkNeedsBuild_外れたあとに呼ぶ_再構築しない()
    {
        var log = new Log();
        using var tester = new WidgetTester();
        await tester.PumpWidget(new Center { Child = new Child { Log = log } });
        await tester.PumpWidget(new Center { Child = new SizedBox() });

        log.State!.Refresh();
        await tester.Pump();

        Assert.Equal(0, log.BuildsAfterDispose);
    }
}
