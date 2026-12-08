namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterNavigation(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // Navigation — vi-VN (Tiếng Việt)
        // ==========================================
        // Navigation Headers
        vi["Nav_Dashboard"] = "Hôm nay";
        vi["Nav_Roadmap"] = "Lộ trình học tập";
        vi["Nav_Vocabulary"] = "Từ vựng";
        vi["Nav_Homophones"] = "Từ đồng âm";
        vi["Nav_Review"] = "Ôn tập ngắt quãng";
        vi["Nav_Test"] = "Luyện tập & Thi";
        vi["Nav_Grammar"] = "Ngữ pháp";
        vi["Nav_Phrases"] = "Cụm từ giao tiếp";
        // Learning Storage (Kho lưu trữ học tập)
        vi["Nav_LearningStorage"] = "Kho lưu trữ";
        vi["Nav_Help"] = "Trung tâm hướng dẫn";
        vi["Nav_Settings"] = "Cài đặt";
        vi["Nav_ThemeToggle"] = "Chuyển giao diện";
        vi["Shell_TooltipDashboard"] = "Bảng tổng quan (Ctrl+1)";
        vi["Shell_TooltipRoadmap"] = "Lộ trình học thích ứng & Cây kỹ năng (Ctrl+9)";
        vi["Shell_SearchTooltip"] = "Tìm kiếm thông minh (Ctrl+K)";
        vi["Search_Placeholder"] = "Tìm kiếm thông minh (Ctrl+K)...";
        vi["Search_SmartNav_Homophones"] = "Phân biệt từ phát âm tương đồng & Mẹo tránh bẫy";
        vi["Search_ClosestSuggestions"] = "Gợi ý gần nhất:";
        vi["Search_SmartNav_Dashboard"] = "Trang chủ & Bảng tổng quan";
        vi["Search_SmartNav_Vocab"] = "Kho từ vựng & Tra cứu chi tiết";
        vi["Search_SmartNav_Review"] = "Ôn tập Flashcard ngắt quãng SM-2";
        vi["Search_SmartNav_Test"] = "Kiểm tra trắc nghiệm & Luyện tập";
        vi["Search_SmartNav_Grammar"] = "Sổ tay & Cấu trúc ngữ pháp";
        vi["Search_SmartNav_Settings"] = "Cài đặt hệ thống & Tùy chọn";
        vi["Search_GrammarRule_Prefix"] = "[Ngữ pháp]";
        // Newly Added Shell Navigation & Tooltips
        // Global Search Quick Navigation
        vi["Search_SmartNav_LearningStorage"] = "Kho lưu trữ từ vựng & ngữ pháp yêu thích";
        // Vocabulary Knowledge Graph
        vi["Nav_KnowledgeGraph"] = "Mạng lưới Ngữ nghĩa";
        vi["Nav_ListeningLab"] = "Luyện phát âm & Nghe";
        // Command Palette
        vi["Palette_Placeholder"] = "Tìm từ vựng hoặc điều hướng nhanh... (Ctrl+K)";
        vi["Palette_FooterHint"] = "↑↓ Duyệt  •  Enter Chọn  •  Esc Đóng";
        vi["Palette_DictationLab"] = "Luyện nghe chép chính tả (Dictation Lab)";
        vi["Palette_NoResults"] = "Không tìm thấy kết quả phù hợp";
        vi["Palette_Category_Action"] = "Hành động";
        vi["Palette_Category_Grammar"] = "Ngữ pháp";
        vi["Palette_Category_Navigation"] = "Điều hướng";
        vi["Palette_Category_Phrase"] = "Giao tiếp";
        vi["Palette_Category_Vocabulary"] = "Từ vựng";
        vi["TitleBar_CommandPaletteHint"] = "Tìm nhanh lệnh, từ vựng, chủ đề... (Ctrl+K)";
        // 6-Hub Navigation (v2.0)
        vi["Hub_CommandCenter"] = "Tổng quan";
        vi["Hub_CommandCenter_Tooltip"] = "Trung tâm điều khiển & Tiến độ học tập (Ctrl+1)";
        vi["Hub_Lexicon"] = "Kho từ vựng";
        vi["Hub_Lexicon_Tooltip"] = "Từ điển, Chủ đề, Từ đồng âm, Kho lưu trữ & Đồ thị tri thức (Ctrl+2)";
        vi["Hub_Review"] = "Ôn tập SRS";
        vi["Hub_Review_Tooltip"] = "Ôn tập ngắt quãng SM-2 / FSRS (Ctrl+3)";
        vi["Hub_Practice"] = "Ôn tập & Luyện thi";
        vi["Hub_Practice_Tooltip"] = "Ôn tập ngắt quãng (Ctrl+3), Thi thử CAT & Luyện nghe (Ctrl+4)";
        vi["Hub_Grammar"] = "Ngữ pháp & Giao tiếp";
        vi["Hub_Grammar_Tooltip"] = "Ngữ pháp, Cụm từ giao tiếp & Mẹo ghi nhớ (Ctrl+5)";
        vi["Hub_RoadmapSystem"] = "Lộ trình";
        vi["Hub_RoadmapSystem_Tooltip"] = "Lộ trình học tập thích ứng TOEIC / IELTS / VSTEP (Ctrl+6)";
        vi["Hub_Settings"] = "Cài đặt";
        vi["Hub_Settings_Tooltip"] = "Giao diện, Ngôn ngữ, Sao lưu & Cập nhật";

        // ==========================================
        // Navigation — en-US (English)
        // ==========================================
        // Navigation Headers
        en["Nav_Dashboard"] = "Today";
        en["Nav_Roadmap"] = "Learning Roadmap";
        en["Nav_Vocabulary"] = "Vocabulary";
        en["Nav_Homophones"] = "Homophones";
        en["Nav_Review"] = "Spaced Review";
        en["Nav_Test"] = "Practice & Test";
        en["Nav_Grammar"] = "Grammar";
        en["Nav_Phrases"] = "Conversation Phrases";
        // Learning Storage
        en["Nav_LearningStorage"] = "Learning Storage";
        en["Nav_Help"] = "Help & Guide";
        en["Nav_Settings"] = "Settings";
        en["Nav_ThemeToggle"] = "Toggle Theme";
        en["Shell_TooltipDashboard"] = "Dashboard (Ctrl+1)";
        en["Shell_TooltipRoadmap"] = "Adaptive Roadmap & Skill Tree (Ctrl+9)";
        en["Shell_SearchTooltip"] = "Smart Search (Ctrl+K)";
        en["Search_Placeholder"] = "Smart search (Ctrl+K)...";
        en["Search_SmartNav_Homophones"] = "Distinguish confusing sound-alikes & phonetic traps";
        en["Search_ClosestSuggestions"] = "Closest suggestions:";
        en["Search_SmartNav_Dashboard"] = "Home & Dashboard Overview";
        en["Search_SmartNav_Vocab"] = "Vocabulary Repository & Search";
        en["Search_SmartNav_Review"] = "Spaced Repetition Review (SM-2)";
        en["Search_SmartNav_Test"] = "Quiz & Knowledge Practice";
        en["Search_SmartNav_Grammar"] = "Grammar Handbook & Structures";
        en["Search_SmartNav_Settings"] = "System Settings & Preferences";
        en["Search_GrammarRule_Prefix"] = "[Grammar]";
        // Newly Added Shell Navigation & Tooltips
        // Global Search Quick Navigation
        en["Search_SmartNav_LearningStorage"] = "Saved vocabulary & grammar learning storage";
        // Vocabulary Knowledge Graph
        en["Nav_KnowledgeGraph"] = "Knowledge Graph";
        en["Nav_ListeningLab"] = "Listening Lab";
        // Command Palette
        en["Palette_Placeholder"] = "Search vocabulary or quick navigate... (Ctrl+K)";
        en["Palette_FooterHint"] = "↑↓ Navigate  •  Enter Select  •  Esc Close";
        en["Palette_DictationLab"] = "Audio Dictation Lab";
        en["Palette_NoResults"] = "No matching commands or words found";
        en["Palette_Category_Action"] = "Action";
        en["Palette_Category_Grammar"] = "Grammar";
        en["Palette_Category_Navigation"] = "Navigation";
        en["Palette_Category_Phrase"] = "Phrase";
        en["Palette_Category_Vocabulary"] = "Vocabulary";
        en["TitleBar_CommandPaletteHint"] = "Quick search commands, words, topics... (Ctrl+K)";
        // 6-Hub Navigation (v2.0)
        en["Hub_CommandCenter"] = "Dashboard";
        en["Hub_CommandCenter_Tooltip"] = "Command Center & Learning Overview (Ctrl+1)";
        en["Hub_Lexicon"] = "Lexicon";
        en["Hub_Lexicon_Tooltip"] = "Dictionary, Topics, Homophones, Storage & Knowledge Graph (Ctrl+2)";
        en["Hub_Review"] = "Review";
        en["Hub_Review_Tooltip"] = "Spaced Repetition Review SM-2 / FSRS (Ctrl+3)";
        en["Hub_Practice"] = "Review & Practice";
        en["Hub_Practice_Tooltip"] = "Spaced Repetition Review (Ctrl+3), Adaptive CAT Tests & Listening Lab (Ctrl+4)";
        en["Hub_Grammar"] = "Grammar";
        en["Hub_Grammar_Tooltip"] = "Grammar Rules, Conversation Phrases & Memory Tips (Ctrl+5)";
        en["Hub_RoadmapSystem"] = "Roadmap";
        en["Hub_RoadmapSystem_Tooltip"] = "Adaptive Study Roadmap for TOEIC / IELTS / VSTEP (Ctrl+6)";
        en["Hub_Settings"] = "Settings";
        en["Hub_Settings_Tooltip"] = "Theme, Language, Backup & Updates";
    }
}
