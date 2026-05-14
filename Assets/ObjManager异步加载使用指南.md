# ObjManager异步加载使用指南

## 概述

ObjManager现在支持异步GameObject实例化功能，仿照ResourceLoader的异步加载机制实现，支持优先级队列、对象池复用和回调机制。

## 初始化

在游戏启动时需要进行以下初始化：

```csharp
// 在MonoBehaviour的Start方法中
void Start()
{
    // 1. 加载AB配置
    AssetBundleManager.Instance.LoadAssetBundleConfig();

    // 2. 初始化ResourceLoader（包含异步协程）
    ResourceLoader.Instance.Init(this);

    // 3. 初始化ObjManager
    ObjManager.Instance.Init(recyclePoolTransform, sceneTransform);
}
```

## 基本使用

### 异步实例化GameObject

```csharp
ObjManager.Instance.AsyncInstantiateObject(
    "Assets/GameData/Prefabs/Model/Cube.prefab",  // 资源路径
    OnInstantiateComplete,                        // 完成回调
    LoadResPriority.High,                         // 加载优先级
    false,                                        // 是否设置场景父节点
    "param1",                                     // 自定义参数
    "param2",
    "param3"
);

// 回调函数
private void OnInstantiateComplete(GameObject obj, object param1, object param2, object param3)
{
    if (obj != null)
    {
        Debug.Log($"加载成功: {obj.name}");
        // 使用obj...
    }
    else
    {
        Debug.Log("加载失败");
    }
}
```

## 高级功能

### 1. 优先级加载

```csharp
// 高优先级（紧急加载）
ObjManager.Instance.AsyncInstantiateObject(path1, callback1, LoadResPriority.High);

// 中优先级（普通加载）
ObjManager.Instance.AsyncInstantiateObject(path2, callback2, LoadResPriority.Mid);

// 低优先级（后台加载）
ObjManager.Instance.AsyncInstantiateObject(path3, callback3, LoadResPriority.Low);
```

### 2. 场景父节点设置

```csharp
// 设置为场景子对象
ObjManager.Instance.AsyncInstantiateObject(
    path,
    callback,
    LoadResPriority.Mid,
    true  // setSceneParent = true
);
```

### 3. 对象池复用

系统会自动检查对象池，如果有可用的对象会立即返回：

```csharp
// 首次加载
long taskId1 = ObjManager.Instance.AsyncInstantiateObject(path, OnFirstLoad, LoadResPriority.High);

private void OnFirstLoad(GameObject obj, object param1, object param2, object param3)
{
    // 使用对象...
    // 回收到对象池
    ObjManager.Instance.ReleaseObject(obj, 5, false, false);
}

// 再次加载（会从池中复用）
long taskId2 = ObjManager.Instance.AsyncInstantiateObject(path, OnReuseLoad, LoadResPriority.High);

private void OnReuseLoad(GameObject obj, object param1, object param2, object param3)
{
    // 复用的对象，立即可用
}
```

### 4. 异步任务状态跟踪

```csharp
// 获取任务ID（返回值为任务唯一标识符）
long taskId = ObjManager.Instance.AsyncInstantiateObject(path, callback);

// 检查任务是否正在加载
bool isLoading = ObjManager.Instance.IsAsyncTaskLoading(taskId);

// 获取当前异步任务数量
int taskCount = ObjManager.Instance.GetAsyncTaskCount();

// 获取所有任务ID
List<long> taskIds = ObjManager.Instance.GetAsyncTaskIds();

// 取消特定任务
bool cancelled = ObjManager.Instance.CancelAsyncTask(taskId);

// 取消所有任务
ObjManager.Instance.CancelAllAsyncTasks();

// 获取任务详细信息
string info = ObjManager.Instance.GetAsyncTaskInfo(taskId);
```

### 5. 异步任务跟踪机制

系统使用字典`m_AsyncLoadingTasks`来跟踪所有正在进行的异步加载任务：

- **任务ID**: 使用递增的long类型ID确保唯一性
- **状态跟踪**: 通过字典实时监控任务状态
- **自动清理**: 任务完成后自动从跟踪字典中移除
- **内存优化**: 使用对象池管理跟踪用的ObjItem对象

## 内部机制

### 异步加载流程

1. **参数验证**：检查路径和回调的有效性
2. **对象池检查**：优先从池中获取可用对象，如有则立即返回
3. **任务ID生成**：为异步任务生成唯一标识符并加入跟踪字典
4. **调用ResourceLoader**：通过ResourceLoader进行异步资源加载
5. **协程处理**：ResourceLoader按优先级处理加载任务
6. **实例化与回调**：加载完成后实例化GameObject，执行回调，从跟踪字典移除任务

### 优先级处理

协程按以下顺序处理任务：
- 首先处理High优先级任务
- 然后处理Mid优先级任务
- 最后处理Low优先级任务

### 对象池管理

- 从池中取出对象时会正确移除（避免重复使用）
- 回收时根据MaxCacheCount决定是否缓存
- 支持智能清理超时的池化对象

## 错误处理

### 参数错误
- 空路径：立即调用回调返回null
- 空回调：记录错误但不执行

### 加载错误
- 资源加载失败：调用回调返回null
- AB包加载失败：记录错误并返回null

## 性能特点

1. **非阻塞加载**：异步加载不阻塞主线程
2. **优先级队列**：确保重要资源优先加载（通过ResourceLoader）
3. **对象池复用**：减少实例化开销，支持智能缓存
4. **资源共享**：与ResourceLoader共享缓存和协程
5. **任务跟踪**：实时监控异步任务状态，支持取消操作
6. **内存优化**：对象池管理和引用计数，避免内存泄漏

## 示例代码

完整示例请参考 `GameStart.cs` 中的 `TestAsyncInstantiate` 方法。

## 注意事项

1. **ResourceLoader初始化**：确保ResourceLoader已正确初始化（它提供异步加载协程）
2. **路径格式**：使用完整AssetBundle路径，如 `"Assets/GameData/Prefabs/Model/Cube.prefab"`
3. **回调线程**：回调在Unity主线程执行，无需担心线程安全
4. **对象生命周期**：异步加载的对象需要手动调用 `ReleaseObject` 回收
5. **优先级使用**：合理设置优先级，避免所有任务都是高优先级

## 调试技巧

- 在回调中检查obj是否为null来判断加载成功
- 使用Debug.Log记录加载过程便于调试
- 通过 `LoadResPriority` 参数控制加载顺序
- 注意对象池的复用情况（相同的对象会被复用）