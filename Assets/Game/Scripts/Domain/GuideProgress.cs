using System;

namespace Garden
{
    public enum Lesson { Map, Gear, Spell, Battle, Shop, Rare, Camp, Results, Druid, Chest, Event, Prestige }

    // При первом чтении посещённые страницы всегда образуют непрерывный отрезок от нуля.
    [Serializable]
    public sealed class GuideProgress
    {
        public string id;
        public int version, page, lastSeen;
        public bool done;
        [NonSerialized] int pages;

        public static int Count(Lesson lesson) => lesson == Lesson.Camp || lesson==Lesson.Results ||
            lesson==Lesson.Druid || lesson==Lesson.Chest || lesson==Lesson.Event || lesson==Lesson.Prestige ? 2 : 3;

        public static GuideProgress Restore(Lesson lesson, int revision, GuideProgress saved)
        {
            if (saved != null && saved.id == lesson.ToString() && saved.version == revision &&
                saved.page >= 0 && saved.page <= saved.lastSeen && saved.lastSeen < Count(lesson) &&
                (!saved.done || saved.lastSeen == Count(lesson)-1))
            {
                saved.pages = Count(lesson);
                return saved;
            }
            return new GuideProgress { id = lesson.ToString(), version = revision, pages = Count(lesson) };
        }

        public bool Visit(int target)
        {
            if (target < 0 || target > lastSeen+1 || target >= pages) return false;
            page = target;
            lastSeen = Math.Max(page, lastSeen);
            return true;
        }

        public bool CanFinish => page == pages-1 && page == lastSeen;
        public bool Finish()
        {
            if (!CanFinish) return false;
            done = true;
            return true;
        }
    }
}
