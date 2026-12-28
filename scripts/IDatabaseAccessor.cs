using Godot;


public interface IDatabaseAccessor<T> where T : Resource
{
    T Get(string entry);
}