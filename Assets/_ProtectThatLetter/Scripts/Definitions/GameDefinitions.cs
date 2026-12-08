namespace ProtectThatLetter.Definitions
{
    /// <summary>
    /// Centralized game-wide constants, organized by category.
    /// </summary>
    public static class GameDefinitions
    {
        /// <summary>
        /// Language codes and default language.
        /// </summary>
        public static class Languages
        {
            public const string VIETNAMESE = "vi";           // Vietnamese language code
            public const string ENGLISH = "en";              // English language code

            public const string DEFAULT_LANGUAGE = ENGLISH;  // Default language
        }

        /// <summary>
        /// Localization-related constants.
        /// </summary>
        public static class Localization
        {
            public const string STRING_TABLE_NAME = "PTL_String_Tables"; // String table name
            public const string LEVEL0_TEXT = "level0_text";
        }

        /// <summary>
        /// Sound effect clip names.
        /// </summary>
        public static class SfxNames
        {
            public const string SFX_NORMAL_BUTTON_CLICKED = "sfx_normal_button_clicked"; // Standard button click SFX
            public const string SFX_DIALOGUE_NEW_LINE = "sfx_dialogue_new_line";
            public const string SFX_SHIELD_HIT = "sfx_shield_hit";
        }

        /// <summary>
        /// Story-related constants.
        /// </summary>
        public static class Story
        {
            public const string STORY_DATA_FOLDER = "StoryData";
            public const string INTRO_STORY_FILE = "IntroStory";
            public const string OUTRO_STORY_FILE = "OutroStory";
        }

        public static class  Tags
        {
            public const string OBSTACLES = "Obstacles";
            public const string PIGEON = "Pigeon";
        }
    }
}