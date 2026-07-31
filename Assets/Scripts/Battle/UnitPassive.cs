public abstract class UnitPassive
{
    protected Unit owner;

    public UnitPassive(Unit owner) => this.owner = owner;

    public abstract void OnEnterField();
    public abstract void OnLeaveField();
}
