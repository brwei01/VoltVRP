using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Routing.Models.Data;

namespace Routing.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";

    [ObservableProperty]
    private RoadNetworkViewModel _roadNetworkViewModel;

    public MainWindowViewModel()
    {
        _roadNetworkViewModel = new RoadNetworkViewModel();
    }

    [RelayCommand]
    private void LoadData()
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var dataPath = Path.Combine(baseDir, "..", "..", "..", "..", "data", "itn", "solent_itn.json");
            var fullPath = Path.GetFullPath(dataPath);

            if (!File.Exists(fullPath))
            {
                Greeting = $"文件不存在: {fullPath}";
                return;
            }

            var data = RoadNetworkDataLoader.LoadFromJson(fullPath);
            RoadNetworkViewModel.LoadRoadNetwork(data);
            Greeting = $"加载成功！节点数: {RoadNetworkViewModel.NodeCount}, 边数: {RoadNetworkViewModel.EdgeCount}";
        }
        catch (Exception ex)
        {
            Greeting = $"加载失败: {ex.Message}";
        }
    }
}

