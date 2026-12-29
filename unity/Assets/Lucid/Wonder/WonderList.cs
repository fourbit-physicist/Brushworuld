namespace Lucid.Wonder
{
    /// A place that shares one word on the wheel with others of its kind: choosing that word opens the list of them.
    /// A place without this has a word of its own, and so does the only one of its list.
    public interface IWonderListed { string List { get; } }
}
