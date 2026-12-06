using Xunit;
using CacheLibrary.Core;

namespace CacheLibrary.Tests;

public class LruCacheTests
{
    //TryGetValue Tests
    [Fact]
    public void TryGetValue_Does_Not_Exist_Returns_False()
    {
        //Arrange
        var cache = new LruCache<string, int>(3);
        
        //Act
        var found = cache.TryGetValue("apple", out var value);
        
        //Assert
        Assert.False(found);
        Assert.Equal(0, value);
    }
    
    
    //Hit on existing key → true, correct value
    [Fact]
    public void TryGetValue_HitOnExistingKey_ReturnTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(3);
        cache.TrySetValue("one", 1);
        cache.TrySetValue("two", 2);
        cache.TrySetValue("three", 3);

        //act
        bool foundKey = cache.TryGetValue("one", out int value);

        //assert
        Assert.True(foundKey);
        Assert.Equal(1, value);

    }
    
    //Hit moves node to head (reorder correctness)
    
    //Hit on a key that's already head → no crash, still returns correct value
    [Fact]
    public void TryGetValue_HitOnExistingKey_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(3);
        cache.TrySetValue("one", 1);
        cache.TrySetValue("two", 2);
        cache.TrySetValue("three", 3);
        // (head)3 --> 2 --> 1
        
        //act
        bool foundKey = cache.TryGetValue("three", out int value);

        //assert
        Assert.True(foundKey);
        Assert.Equal(3, value);
    }
    
    //TrySetValue Tests
    [Fact]
    public void TrySetValue_NewKeyUnderCapacity_BecomesHead()
    {
        //Arrange
        var cache = new LruCache<string, int>(3);
        
        //Act
        var setResult = cache.TrySetValue("banana", 1);
        cache.TryGetValue("banana", out var value);
        
        //Assert
        Assert.True(setResult);
        Assert.Equal(1, value);
    }
    
    
    //Existing key → value updates, moves to head
    [Fact]
    public void TrySetValue_UpdateValueOfExistingKey_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(2);
        cache.TrySetValue("one", 1);
        cache.TrySetValue("two", 2);

        //act
        int initValue, newValue;
        cache.TryGetValue("one", out initValue);
        cache.TrySetValue("one", 11);
        
        bool keyOneStillPresent, keyTwoStillPresent;
        keyOneStillPresent = cache.TryGetValue("one", out newValue);
        keyTwoStillPresent = cache.TryGetValue("two", out int value);

        //assert
        Assert.True(keyOneStillPresent);
        Assert.True(keyTwoStillPresent);
        Assert.NotEqual(newValue, initValue);

    }
    
    //New key, cache at capacity → evicts LRU (tail), new key becomes head
    [Fact]
    public void TrySet_NewKey_InCacheAtCapacity_EvictsLRUKey_SetsNewKeyToHead_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(3);
        cache.TrySetValue("one", 1);
        cache.TrySetValue("two", 2);
        cache.TrySetValue("three", 3);

        int value;
        cache.TryGetValue("one", out value);
        cache.TryGetValue("two", out value);
        cache.TryGetValue("three", out value);
        // 3,2,1 LRU is 1

        //act
        bool setNewKey = cache.TrySetValue("four", 4);
        bool prevLRU = cache.TryGetValue("one", out value);
        // 4,3,2
        
        
        //assert
        Assert.True(setNewKey);
        Assert.False(prevLRU);
    }
    
    //Single-item cache (capacity 1), insert second key → evicts the only item cleanly (your head==tail edge case)
    [Fact]
    public void TrySetValue_SingleItemCache_NewInsertion_EvictsThenAddNewKey_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(1);
        cache.TrySetValue("testkey1", 1);

        //act
        bool setNewKey = cache.TrySetValue("testkey2", 2);
        bool isRemovedT1 = cache.TryGetValue("testkey1", out int value1);
        bool isRemovedT2 = cache.TryGetValue("testkey2", out int value2);
        
        //assert
        Assert.True(setNewKey);
        Assert.False(isRemovedT1);
        Assert.True(isRemovedT2);

    }
    
    //TryRemoveValue Tests
    
    //TODO
    //Remaining TryRemoveValue tests
    //Remove missing key → false
    [Fact]
    public void TryRemoveValue_RemoveMissingKey_returnsFalse()
    {
        //arrange
        var cache = new LruCache<string, int>(2);
        cache.TrySetValue("one", 1);
        cache.TrySetValue("two", 2);

        //act
        bool removeMissingKey = cache.TryRemoveValue("three");

        //assert
        Assert.False(removeMissingKey);

    }
    //Remove existing key (middle of list) → true, list stays valid
    [Fact]
    public void TryRemoveValue_RemoveExistingKeyFromTheMiddleOfTheList_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(5);

        cache.TrySetValue("one", 1);
        cache.TrySetValue("two", 2);
        cache.TrySetValue("three", 3);
        cache.TrySetValue("four", 4);
        cache.TrySetValue("five", 5);

        //act
        // remove "four"
        bool removeMiddleKey = cache.TryRemoveValue("four");

        bool stillPresentOne, stillPresentTwo, stillPresentThree, stillPresentFour, stillPresentFive;
        int value;

        stillPresentOne = cache.TryGetValue("one", out value);
        stillPresentTwo = cache.TryGetValue("two", out value);
        stillPresentThree = cache.TryGetValue("three", out value);
        stillPresentFour = cache.TryGetValue("four", out value);
        stillPresentFive = cache.TryGetValue("five", out value);

        //assert
        Assert.True(removeMiddleKey);
        Assert.True(stillPresentOne);
        Assert.True(stillPresentTwo);
        Assert.True(stillPresentThree);
        Assert.False(stillPresentFour);
        Assert.True(stillPresentFive);

    }
    
    //Remove head → _head updates correctly
    [Fact]
    public void TryRemoveValue_RemovingTheHeadValue_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(3);
        cache.TrySetValue("testkey1", 1);
        cache.TrySetValue("testkey2", 2);
        cache.TrySetValue("testkey3", 3);
        
        //act
        int value1, value2, value3 = 0;
        cache.TryGetValue("testkey1", out value1);
        cache.TryGetValue("testkey2", out value2);
        cache.TryGetValue("testkey2", out value2);
        cache.TryGetValue("testkey3", out value3);
        cache.TryGetValue("testkey3", out value3);
        cache.TryGetValue("testkey3", out value3);
        
        bool isRemoved = cache.TryRemoveValue("testkey3");
        bool stillInCache1 = cache.TryGetValue("testkey1", out value1);
        bool stillInCache2 = cache.TryGetValue("testkey2", out value2);
        bool stillInCache3 = cache.TryGetValue("testkey3", out value3);
        
        //assert
        Assert.True(isRemoved);
        Assert.True(stillInCache1);
        Assert.True(stillInCache2);
        Assert.False(stillInCache3);
    }
    
    //Remove tail → _tail updates correctly
    [Fact]
    public void TryRemoveValue_RemovingTheTailValue_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(3);
        cache.TrySetValue("testkey1", 1);
        cache.TrySetValue("testkey2", 2);
        cache.TrySetValue("testkey3", 3);
        
        //act
        int value1, value2, value3 = 0;
        cache.TryGetValue("testkey1", out value1);
        cache.TryGetValue("testkey2", out value2);
        cache.TryGetValue("testkey2", out value2);
        cache.TryGetValue("testkey3", out value3);
        cache.TryGetValue("testkey3", out value3);
        cache.TryGetValue("testkey3", out value3);

        bool isRemoved = cache.TryRemoveValue("testkey1");
        bool stillInCache1 = cache.TryGetValue("testkey1", out value1);
        bool stillInCache2 = cache.TryGetValue("testkey2", out value2);
        bool stillInCache3 = cache.TryGetValue("testkey3", out value3);

        //assert
        Assert.True(isRemoved);
        Assert.False(stillInCache1);
        Assert.True(stillInCache2);
        Assert.True(stillInCache3);

    }
    
    //Remove the only item in a single-item cache → _head/_tail both become null
    [Fact]
    public void TryRemoveValue_RemovingTheOnlyItemInCache_HeadandTailBecomeNull_ReturnsTrue()
    {
        //arrange
        var cache = new LruCache<string, int>(3);
        
        //act
        cache.TrySetValue("testkey", 1);
        cache.TryRemoveValue("testkey");
        bool isInCache = cache.TryGetValue("testkey", out var value);

        //assert
        Assert.Equal(0, value);
        Assert.False(isInCache);
    }
}