using ApiSpecs;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    stop.Cancel();
};
return await new Commands(Console.Out, Console.Error, SpecComparison.ImageTags).RunAsync(
    args,
    stop.Token
);
