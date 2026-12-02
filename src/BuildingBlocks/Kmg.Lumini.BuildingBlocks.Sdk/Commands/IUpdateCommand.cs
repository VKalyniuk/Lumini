namespace Kmg.Lumini.BuildingBlocks.Sdk.Commands;

public interface IUpdateCommand : ICommand
{
    public Guid Id { get; set; }
}
