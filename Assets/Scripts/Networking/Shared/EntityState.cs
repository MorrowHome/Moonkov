using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.MP_FPS;

[assembly: RegisterGenericComponentType(typeof(EntityState<AirlockClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<ArenaMatch>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<BountyClashClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<BountyClashWorld>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<ClashBotRegistry>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<DollSingerEnemyBrain>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<LightSwitchClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<OnlineRaidWorld>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidChatClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidDeathBagClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidInventoryClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidInventoryState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidLootContainers>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidMissionWorld>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<RaidPersistenceContext>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<TacticalItemClientState>))]
[assembly: RegisterGenericComponentType(typeof(EntityState<TacticalServerWorld>))]

// 实体只保存标记。每个 World 单独持有 C# 对象，避免不同世界的同号实体共用状态。
public struct EntityState<T> : IComponentData where T : class { }

public static class EntityStateExtensions {
    public static void AddState<T>(this EntityManager manager, Entity entity, T value) where T : class {
        var store = manager.World.GetOrCreateSystemManaged<EntityStateSystem>();
        manager.AddComponent<EntityState<T>>(entity);
        store.Set(entity, value);
    }

    public static T GetState<T>(this EntityManager manager, Entity entity) where T : class =>
        manager.World.GetExistingSystemManaged<EntityStateSystem>().Get<T>(entity);
}

[WorldSystemFilter(WorldSystemFilterFlags.ClientSimulation | WorldSystemFilterFlags.ServerSimulation | WorldSystemFilterFlags.ThinClientSimulation)]
[UpdateInGroup(typeof(InitializationSystemGroup))]
public partial class EntityStateSystem : SystemBase {
    readonly Dictionary<(Entity Entity, ComponentType Type), object> values = new();
    readonly List<(Entity Entity, ComponentType Type)> expired = new();

    internal void Set<T>(Entity entity, T value) where T : class {
        var key = (entity, ComponentType.ReadOnly<EntityState<T>>());
        if (values.TryGetValue(key, out var previous) && previous is IDisposable disposable &&
            !ReferenceEquals(previous, value)) disposable.Dispose();
        values[key] = value;
    }

    internal T Get<T>(Entity entity) where T : class =>
        (T)values[(entity, ComponentType.ReadOnly<EntityState<T>>())];

    protected override void OnUpdate() {
        foreach (var key in values.Keys)
            if (!EntityManager.Exists(key.Entity) || !EntityManager.HasComponent(key.Entity, key.Type))
                expired.Add(key);
        foreach (var key in expired) {
            if (values[key] is IDisposable disposable) disposable.Dispose();
            values.Remove(key);
        }
        expired.Clear();
    }

    protected override void OnDestroy() {
        foreach (var value in values.Values)
            if (value is IDisposable disposable) disposable.Dispose();
        values.Clear();
    }
}
