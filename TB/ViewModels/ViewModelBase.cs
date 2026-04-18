using CommunityToolkit.Mvvm.ComponentModel;

namespace TB.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public virtual string Title => string.Empty;
}

public interface IAsyncLoadable
{
    Task LoadAsync();
}
