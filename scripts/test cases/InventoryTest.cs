using Godot;
using System;

public partial class InventoryTest : TrainwreckedLevel
{
    [Export] public InventoryComponent TestInventory { get; set; }

    static readonly ItemDefinition Coal = new("coal", "Coal");
    static readonly ItemDefinition CoalDuplicate = new("coal", "Coal Lump");
    static readonly ItemDefinition Wood = new("wood", "Wood");
    static readonly ItemDefinition Iron = new("iron", "Iron");

    // PRECONDITION: TestInventory points to a valid InventoryComponent node in the scene tree.
    public override void _Ready()
    {
        base._Ready();
        Assertions.AssertAll(
            StartsEmptyWithDefaultCapacity,
            AddStoresItemAndUpdatesQueries,
            AddAllowsDuplicateItemIds,
            MatchingUsesItemIdNotInstance,
            RemoveDeletesFirstMatchingIdOnly,
            RemoveMissingIdThrowsAndLeavesInventoryUnchanged,
            AddNullThrows,
            AddWhenFullThrows,
            RemoveRejectsInvalidIds,
            ContainsTreatsNullAsMissing,
            NumberOfCountsMatchingIds,
            CapacityCanGrowAndShrinkWhenCountAllows,
            CapacityCannotShrinkBelowCount,
            CapacityBelowOneClampsToOne,
            ClearRemovesItemsAndKeepsCapacity,
            ToStringIncludesNodeNameAndItems
        );
        Debug.Log("InventoryTest passed.");
    }

    void StartsEmptyWithDefaultCapacity()
    {
        Assertions.AssertEquals(0, TestInventory.Count, "new inventory count");
        Assertions.AssertTrue(TestInventory.IsEmpty(), "new inventory is empty");
        Assertions.AssertFalse(TestInventory.IsFull(), "new inventory is not full");
        Assertions.AssertEquals(64, TestInventory.Capacity, "default capacity");
        Assertions.AssertFalse(TestInventory.Contains("coal"), "empty inventory does not contain coal");
        Assertions.AssertEquals(0, TestInventory.NumberOf("coal"), "empty inventory coal count");
        Assertions.AssertEquals($"{TestInventory.Name}: []", TestInventory.ToString(), "empty inventory string");
    }

    void AddStoresItemAndUpdatesQueries()
    {
        ResetInventory();

        TestInventory.Add(Coal);

        Assertions.AssertEquals(1, TestInventory.Count, "count after add");
        Assertions.AssertFalse(TestInventory.IsEmpty(), "inventory with an item is not empty");
        Assertions.AssertTrue(TestInventory.Contains("coal"), "contains added item id");
        Assertions.AssertFalse(TestInventory.Contains("wood"), "does not contain a different id");
        Assertions.AssertEquals(1, TestInventory.NumberOf("coal"), "count of added item id");
        Assertions.AssertEquals($"{TestInventory.Name}: [{Coal}]", TestInventory.ToString(), "string after add");
    }

    void AddAllowsDuplicateItemIds()
    {
        ResetInventory();

        TestInventory.Add(Coal);
        TestInventory.Add(CoalDuplicate);

        Assertions.AssertEquals(2, TestInventory.Count, "count after adding two coal entries");
        Assertions.AssertTrue(TestInventory.Contains("coal"), "contains coal after duplicates");
        Assertions.AssertEquals(2, TestInventory.NumberOf("coal"), "duplicate coal count");
    }

    void MatchingUsesItemIdNotInstance()
    {
        ResetInventory();
        TestInventory.Add(Coal);

        Assertions.AssertTrue(Coal.Equals(CoalDuplicate), "same ItemId compares equal");
        Assertions.AssertTrue(TestInventory.Contains(CoalDuplicate.ItemId), "lookup uses ItemId");
        Assertions.AssertEquals(1, TestInventory.NumberOf(CoalDuplicate.ItemId), "count uses ItemId");

        TestInventory.Remove(CoalDuplicate.ItemId);

        Assertions.AssertEquals(0, TestInventory.Count, "remove by equivalent ItemId");
        Assertions.AssertTrue(TestInventory.IsEmpty(), "inventory empty after id-based remove");
    }

    void RemoveDeletesFirstMatchingIdOnly()
    {
        ResetInventory();
        TestInventory.Add(Coal);
        TestInventory.Add(Wood);
        TestInventory.Add(CoalDuplicate);

        TestInventory.Remove("coal");

        Assertions.AssertEquals(2, TestInventory.Count, "count after removing first coal");
        Assertions.AssertTrue(TestInventory.Contains("coal"), "second coal remains");
        Assertions.AssertTrue(TestInventory.Contains("wood"), "wood remains");
        Assertions.AssertEquals(1, TestInventory.NumberOf("coal"), "one coal remains");
        Assertions.AssertEquals($"{TestInventory.Name}: [{Wood}, {CoalDuplicate}]", TestInventory.ToString(), "first matching coal was removed");
    }

    void RemoveMissingIdThrowsAndLeavesInventoryUnchanged()
    {
        ResetInventory();
        TestInventory.Add(Wood);

        Assertions.AssertThrows<InvalidOperationException>(() => TestInventory.Remove("coal"), "remove missing id");
        Assertions.AssertEquals(1, TestInventory.Count, "missing remove does not change count");
        Assertions.AssertTrue(TestInventory.Contains("wood"), "missing remove leaves existing item");
    }

    void AddNullThrows()
    {
        ResetInventory();

        Assertions.AssertThrows<ArgumentNullException>(() => TestInventory.Add(null), "add null item");
        Assertions.AssertTrue(TestInventory.IsEmpty(), "null add does not store an item");
    }

    void AddWhenFullThrows()
    {
        ResetInventory(2);
        TestInventory.Add(Coal);
        TestInventory.Add(Wood);

        Assertions.AssertTrue(TestInventory.IsFull(), "inventory is full at capacity");
        Assertions.AssertThrows<InvalidOperationException>(() => TestInventory.Add(Iron), "add when full");
        Assertions.AssertEquals(2, TestInventory.Count, "full add does not change count");
        Assertions.AssertFalse(TestInventory.Contains("iron"), "full add does not store the extra item");
    }

    void RemoveRejectsInvalidIds()
    {
        ResetInventory();
        TestInventory.Add(Coal);

        Assertions.AssertThrows<ArgumentNullException>(() => TestInventory.Remove(null), "remove null id");
        Assertions.AssertThrows<ArgumentException>(() => TestInventory.Remove(""), "remove empty id");
        Assertions.AssertThrows<ArgumentException>(() => TestInventory.Remove("   "), "remove whitespace id");
        Assertions.AssertEquals(1, TestInventory.Count, "invalid remove does not change count");
        Assertions.AssertTrue(TestInventory.Contains("coal"), "invalid remove leaves stored item");
    }

    void ContainsTreatsNullAsMissing()
    {
        ResetInventory();
        TestInventory.Add(Coal);

        Assertions.AssertFalse(TestInventory.Contains(null), "null id is not contained");
        Assertions.AssertTrue(TestInventory.Contains("coal"), "null lookup does not disturb stored items");
    }

    void NumberOfCountsMatchingIds()
    {
        ResetInventory();
        TestInventory.Add(Coal);
        TestInventory.Add(Wood);
        TestInventory.Add(CoalDuplicate);

        Assertions.AssertEquals(2, TestInventory.NumberOf("coal"), "coal count");
        Assertions.AssertEquals(1, TestInventory.NumberOf("wood"), "wood count");
        Assertions.AssertEquals(0, TestInventory.NumberOf("iron"), "missing id count");
        Assertions.AssertEquals(0, TestInventory.NumberOf(null), "null id count");
        Assertions.AssertEquals(0, TestInventory.NumberOf("Coal"), "id match is case-sensitive");
        Assertions.AssertFalse(TestInventory.Contains("Coal"), "contains is case-sensitive");
    }

    void CapacityCanGrowAndShrinkWhenCountAllows()
    {
        ResetInventory(2);
        TestInventory.Add(Coal);

        TestInventory.Capacity = 4;
        Assertions.AssertEquals(4, TestInventory.Capacity, "capacity can grow");
        Assertions.AssertFalse(TestInventory.IsFull(), "growing capacity leaves room");

        TestInventory.Capacity = 1;
        Assertions.AssertEquals(1, TestInventory.Capacity, "capacity can shrink to current count");
        Assertions.AssertTrue(TestInventory.IsFull(), "shrinking to count fills the inventory");
        Assertions.AssertEquals(1, TestInventory.Count, "shrinking to count keeps items");
    }

    void CapacityCannotShrinkBelowCount()
    {
        ResetInventory(4);
        TestInventory.Add(Coal);
        TestInventory.Add(Wood);

        TestInventory.Capacity = 1;

        Assertions.AssertEquals(4, TestInventory.Capacity, "capacity below count is ignored");
        Assertions.AssertEquals(2, TestInventory.Count, "ignored shrink does not drop items");
        Assertions.AssertTrue(TestInventory.Contains("coal"), "ignored shrink keeps coal");
        Assertions.AssertTrue(TestInventory.Contains("wood"), "ignored shrink keeps wood");
    }

    void CapacityBelowOneClampsToOne()
    {
        ResetInventory();

        TestInventory.Capacity = 0;
        Assertions.AssertEquals(1, TestInventory.Capacity, "zero capacity clamps to one");
        Assertions.AssertFalse(TestInventory.IsFull(), "clamped empty inventory is not full");

        TestInventory.Add(Coal);
        Assertions.AssertTrue(TestInventory.IsFull(), "capacity one is full after a single add");

        ResetInventory(4);
        TestInventory.Capacity = -8;
        Assertions.AssertEquals(4, TestInventory.Capacity, "negative capacity is below count and is ignored");
    }

    void ClearRemovesItemsAndKeepsCapacity()
    {
        ResetInventory(3);
        TestInventory.Add(Coal);
        TestInventory.Add(Wood);

        TestInventory.Clear();

        Assertions.AssertEquals(0, TestInventory.Count, "clear empties the inventory");
        Assertions.AssertTrue(TestInventory.IsEmpty(), "clear leaves inventory empty");
        Assertions.AssertFalse(TestInventory.IsFull(), "cleared inventory is not full");
        Assertions.AssertEquals(3, TestInventory.Capacity, "clear keeps capacity");
        Assertions.AssertFalse(TestInventory.Contains("coal"), "clear removes stored ids");
        Assertions.AssertEquals($"{TestInventory.Name}: []", TestInventory.ToString(), "string after clear");
    }

    void ToStringIncludesNodeNameAndItems()
    {
        ResetInventory();
        TestInventory.Add(Coal);
        TestInventory.Add(Wood);

        Assertions.AssertEquals(
            $"{TestInventory.Name}: [{Coal}, {Wood}]",
            TestInventory.ToString(),
            "inventory string lists stored items");
    }

    void ResetInventory(int capacity = 64)
    {
        TestInventory.Clear();
        TestInventory.Capacity = capacity;
    }
}
