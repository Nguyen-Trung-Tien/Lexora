namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterPhrases(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // Conversation Phrases — vi-VN (Tiếng Việt)
        // ==========================================
        vi["Phrases_HeaderTitle"] = "Cụm từ Giao tiếp & Phản xạ Hội thoại";
        vi["Phrases_HeaderSubtitle"] = "Luyện mẫu câu thực tế TOEIC, IELTS, VSTEP theo sắc thái, biến thể và ghi nhớ ngắt quãng SM-2";
        vi["Phrases_Subtitle"] = "Luyện mẫu câu giao tiếp & phản xạ hội thoại theo ngữ cảnh";
        vi["Phrases_StatFavorites"] = "Yêu thích:";
        vi["Phrases_FilterAll"] = "Tất cả";
        vi["Phrases_FilterFavorites"] = "Yêu thích";
        vi["Phrases_FilterDue"] = "Đến hạn ôn";
        vi["Phrases_MoreFilters"] = "Bộ lọc khác";
        vi["Phrases_StartRoleplay"] = "Luyện Roleplay";
        vi["Phrases_AddButton"] = "Thêm mẫu câu";
        vi["Phrases_ImportExportButton"] = "Nhập / Xuất";
        vi["Phrases_SmartImport"] = "Nhập thông minh...";
        vi["Phrases_ImportAction"] = "Nhập từ tệp...";
        vi["Phrases_CopyTemplateAction"] = "Sao chép mẫu JSON chuẩn";
        vi["Phrases_ExportJsonAction"] = "Xuất JSON (.json)";
        vi["Phrases_ExportCsvAction"] = "Xuất CSV (.csv)";
        vi["Phrases_ExportTxtAction"] = "Xuất Text (.txt)";
        vi["Phrases_AudioSettings"] = "Giọng đọc & Tốc độ";
        vi["Phrases_VoiceAccent"] = "Giọng phát âm";
        vi["Phrases_PlaybackSpeed"] = "Tốc độ đọc";
        vi["Phrases_SearchPlaceholder"] = "Tìm câu hỏi, gợi ý trả lời, từ khóa hoặc lỗi hay gặp...";
        vi["Phrases_RegisterAll"] = "Mọi sắc thái";
        vi["Phrases_RegisterNeutral"] = "Trung tính (Neutral)";
        vi["Phrases_RegisterFormal"] = "Trang trọng (Formal)";
        vi["Phrases_RegisterCasual"] = "Thân mật (Casual)";
        vi["Phrases_RegisterIdiomatic"] = "Thành ngữ (Idiomatic)";
        vi["Phrases_ExamAll"] = "Mọi kỳ thi";
        vi["Phrases_ResetFilters"] = "Đặt lại";
        vi["Phrases_StopAudio"] = "Dừng đọc";
        vi["Phrases_EmptyTitle"] = "Chưa tìm thấy mẫu câu phù hợp";
        vi["Phrases_EmptySubtitle"] = "Thử thay đổi bộ lọc, tìm kiếm bằng từ khóa khác hoặc thêm cụm từ mới.";
        vi["Phrases_SelectPromptHint"] = "Chọn một mẫu câu bên trái để xem chi tiết hội thoại, biến thể và luyện phát âm.";
        vi["Phrases_AddToReviewQueue"] = "Đưa vào ôn tập";
        vi["Phrases_PlayFullDialogue"] = "Nghe hội thoại";
        vi["Phrases_DialogueExchangeHeader"] = "Hội thoại mẫu (Dialogue Flow)";
        vi["Phrases_SpeakerAPrompt"] = "NGƯỜI NÓI A — CÂU HỎI / TÌNH HUỐNG";
        vi["Phrases_SpeakerBResponse"] = "NGƯỜI NÓI B — PHẢN HỒI MẪU";
        vi["Phrases_Listen"] = "Nghe mẫu";
        vi["Phrases_ShadowAudio"] = "Nghe & Nhại (Shadow)";
        vi["Phrases_CopyPrompt"] = "Sao chép câu mở đầu";
        vi["Phrases_CopyResponse"] = "Sao chép câu phản hồi";
        vi["Phrases_KeyPhrasesHeader"] = "Từ khóa & Cấu trúc cốt lõi (Key Phrases)";
        vi["Phrases_VariationsHeader"] = "So sánh biến thể sắc thái (Formality Comparison)";
        vi["Phrases_FormalVariationLabel"] = "Biến thể Trang trọng (Formal Alternative)";
        vi["Phrases_CasualVariationLabel"] = "Biến thể Tự nhiên / Thân mật (Casual Alternative)";
        vi["Phrases_AdditionalNotesLabel"] = "Gợi ý mở rộng & Ghi chú";
        vi["Phrases_CommonMistakesLabel"] = "Lỗi thường gặp của người Việt";
        vi["Phrases_RoleplayTitle"] = "Chế độ Phản xạ Hội thoại & Shadowing";
        vi["Phrases_ExitRoleplay"] = "Thoát luyện tập";
        vi["Phrases_RoleplayPromptHeader"] = "Lắng nghe câu nói mở đầu (Speaker A)";
        vi["Phrases_RoleplayYourTurn"] = "Lượt phản hồi của bạn (Nhẩm nói hoặc gõ thử câu trả lời B)";
        vi["Phrases_RoleplayYourTurnPlaceholder"] = "Ví dụ: Gõ nhanh câu phản hồi bằng tiếng Anh trước khi xem đáp án mẫu...";
        vi["Phrases_RoleplayReveal"] = "Xem đáp án gợi ý & Từ khóa";
        vi["Phrases_RoleplayModelResponse"] = "Đáp án gợi ý chuẩn bản xứ (Speaker B)";
        vi["Phrases_RoleplayCompletedTitle"] = "Bạn đã hoàn thành lượt luyện phản xạ hôm nay!";
        vi["Phrases_RoleplayEmpty"] = "Không có mẫu câu phù hợp bộ lọc hiện tại để luyện Roleplay.";

        // Editor Dialog Keys
        vi["Phrases_AddTitle"] = "Thêm cụm từ giao tiếp mới";
        vi["Phrases_EditTitle"] = "Chỉnh sửa cụm từ giao tiếp";
        vi["Phrases_QuickTemplates"] = "Mẫu gợi ý nhanh theo ngữ cảnh";
        vi["Phrases_SelectTemplateHint"] = "Chọn tình huống mẫu...";
        vi["Phrases_ApplyTemplate"] = "Áp dụng mẫu";
        vi["Phrases_CategoryLabel"] = "Ngữ cảnh / Tình huống (Scenario)";
        vi["Phrases_ContextTagLabel"] = "Thẻ tình huống chi tiết";
        vi["Phrases_ContextTagPlaceholder"] = "Ví dụ: Meeting, Airport Gate, Part 3...";
        vi["Phrases_CefrLabel"] = "Trình độ CEFR";
        vi["Phrases_RegisterLabel"] = "Sắc thái giao tiếp";
        vi["Phrases_ExamTargetLabel"] = "Định hướng kỳ thi";
        vi["Phrases_PromptSentenceLabel"] = "Câu mở đầu / Câu hỏi (Speaker A) *";
        vi["Phrases_PromptSentencePlaceholder"] = "Nhập câu hỏi hoặc lời thoại mở đầu bằng tiếng Anh...";
        vi["Phrases_PromptTranslationLabel"] = "Nghĩa tiếng Việt (Speaker A)";
        vi["Phrases_PromptTranslationPlaceholder"] = "Dịch nghĩa câu mở đầu...";
        vi["Phrases_SampleResponseLabel"] = "Câu phản hồi mẫu (Speaker B) *";
        vi["Phrases_SampleResponsePlaceholder"] = "Nhập câu phản hồi tự nhiên bằng tiếng Anh...";
        vi["Phrases_ResponseTranslationLabel"] = "Nghĩa tiếng Việt (Speaker B)";
        vi["Phrases_ResponseTranslationPlaceholder"] = "Dịch nghĩa câu phản hồi...";
        vi["Phrases_KeyPhrasesLabel"] = "Từ khóa cốt lõi (phân tách bằng dấu ; )";
        vi["Phrases_KeyPhrasesPlaceholder"] = "Ví dụ: on the same page; walk through; deliverable";
        vi["Phrases_VariationPlaceholder"] = "Nhập cách diễn đạt thay thế...";
        vi["Phrases_CommonMistakesPlaceholder"] = "Ví dụ: Tránh dịch sát 'discuss about' thay vì 'discuss'...";
        vi["Phrases_AdditionalNotesPlaceholder"] = "Ghi chú thêm về ngữ điệu hoặc tình huống sử dụng...";
        vi["Phrases_MarkFavorite"] = "Đánh dấu cụm từ yêu thích";
        vi["Phrases_ValidationRequiredTitle"] = "Thiếu thông tin bắt buộc";
        vi["Phrases_ValidationRequiredMsg"] = "Vui lòng nhập đầy đủ Câu mở đầu (Speaker A), Câu phản hồi mẫu (Speaker B) và nghĩa tiếng Việt tương ứng.";

        // Feedback, Confirmations & Import/Export
        vi["Phrases_SaveSuccess"] = "Đã lưu cụm từ giao tiếp thành công.";
        vi["Phrases_DeleteSuccess"] = "Đã xóa cụm từ giao tiếp.";
        vi["Phrases_Copied"] = "Đã sao chép vào khay nhớ tạm.";
        vi["Phrases_EnqueuedReview"] = "Đã thêm cụm từ vào hàng đợi ôn tập SM-2.";
        vi["Phrases_DeleteConfirmTitle"] = "Xác nhận xóa mẫu câu";
        vi["Phrases_DeleteConfirmMsg"] = "Bạn có chắc chắn muốn xóa mẫu câu:\n\"{0}\"?";
        vi["Phrases_ImportConflictTitle"] = "Xử lý câu trùng lặp khi nhập";
        vi["Phrases_ImportConflictMsg"] = "Nếu tệp có mẫu câu đã tồn tại (trùng câu mở đầu), bạn muốn xử lý thế nào?";
        vi["Phrases_ImportSkipDuplicates"] = "Bỏ qua câu trùng";
        vi["Phrases_ImportOverwriteDuplicates"] = "Cập nhật ghi đè";
        vi["Phrases_ImportSummaryFormat"] = "Nhập xong: Thêm {0}, Cập nhật {1}, Bỏ qua {2}.";
        vi["Phrases_ImportTooLarge"] = "Tệp vượt quá giới hạn bảo mật tối đa 20 MB.";
        vi["Phrases_ExportSuccessTitle"] = "Xuất dữ liệu thành công";
        vi["Phrases_ExportSuccessMsg"] = "Đã lưu tệp an toàn tại:\n{0}";
        vi["Phrases_ErrorLoad"] = "Lỗi tải cụm từ";
        vi["Phrases_ErrorSave"] = "Lỗi lưu cụm từ";
        vi["Phrases_ErrorDelete"] = "Lỗi xóa cụm từ";
        vi["Phrases_ErrorAudio"] = "Lỗi phát âm thanh";
        vi["Phrases_ErrorImport"] = "Lỗi nhập tệp";
        vi["Phrases_ErrorExport"] = "Lỗi xuất tệp";

        // ==========================================
        // Conversation Phrases — en-US (English)
        // ==========================================
        en["Phrases_HeaderTitle"] = "Conversation Phrases & Dialogue Fluency";
        en["Phrases_HeaderSubtitle"] = "Master practical TOEIC, IELTS & VSTEP dialogues with tone registers, variations, and SM-2 spaced recall";
        en["Phrases_Subtitle"] = "Practice practical conversation dialogues and situational responses";
        en["Phrases_StatFavorites"] = "Favorites:";
        en["Phrases_FilterAll"] = "All";
        en["Phrases_FilterFavorites"] = "Favorites";
        en["Phrases_FilterDue"] = "Due for Review";
        en["Phrases_MoreFilters"] = "More Filters";
        en["Phrases_StartRoleplay"] = "Roleplay Practice";
        en["Phrases_AddButton"] = "Add Phrase";
        en["Phrases_ImportExportButton"] = "Import / Export";
        en["Phrases_SmartImport"] = "Smart Import...";
        en["Phrases_ImportAction"] = "Import File...";
        en["Phrases_CopyTemplateAction"] = "Copy JSON sample template";
        en["Phrases_ExportJsonAction"] = "Export JSON (.json)";
        en["Phrases_ExportCsvAction"] = "Export CSV (.csv)";
        en["Phrases_ExportTxtAction"] = "Export Text (.txt)";
        en["Phrases_AudioSettings"] = "Voice & Speed";
        en["Phrases_VoiceAccent"] = "Voice Accent";
        en["Phrases_PlaybackSpeed"] = "Playback Speed";
        en["Phrases_SearchPlaceholder"] = "Search prompts, responses, key phrases or common mistakes...";
        en["Phrases_RegisterAll"] = "All Registers";
        en["Phrases_RegisterNeutral"] = "Neutral";
        en["Phrases_RegisterFormal"] = "Formal";
        en["Phrases_RegisterCasual"] = "Casual";
        en["Phrases_RegisterIdiomatic"] = "Idiomatic";
        en["Phrases_ExamAll"] = "All Exams";
        en["Phrases_ResetFilters"] = "Reset";
        en["Phrases_StopAudio"] = "Stop";
        en["Phrases_EmptyTitle"] = "No matching conversation phrases";
        en["Phrases_EmptySubtitle"] = "Adjust your scenario/register filters, try another keyword, or create a new phrase.";
        en["Phrases_SelectPromptHint"] = "Select a phrase from the left pane to inspect dialogue variations and listen.";
        en["Phrases_AddToReviewQueue"] = "Queue Review";
        en["Phrases_PlayFullDialogue"] = "Play Dialogue";
        en["Phrases_DialogueExchangeHeader"] = "Dialogue Exchange Flow";
        en["Phrases_SpeakerAPrompt"] = "SPEAKER A — PROMPT / SITUATION";
        en["Phrases_SpeakerBResponse"] = "SPEAKER B — MODEL RESPONSE";
        en["Phrases_Listen"] = "Listen";
        en["Phrases_ShadowAudio"] = "Shadow Audio";
        en["Phrases_CopyPrompt"] = "Copy prompt sentence";
        en["Phrases_CopyResponse"] = "Copy sample response";
        en["Phrases_KeyPhrasesHeader"] = "Core Key Phrases";
        en["Phrases_VariationsHeader"] = "Formality & Tone Comparison";
        en["Phrases_FormalVariationLabel"] = "Formal Alternative";
        en["Phrases_CasualVariationLabel"] = "Casual Alternative";
        en["Phrases_AdditionalNotesLabel"] = "Expansion Suggestions & Notes";
        en["Phrases_CommonMistakesLabel"] = "Common Mistakes (Vietnamese Learners)";
        en["Phrases_RoleplayTitle"] = "Interactive Roleplay & Shadowing Mode";
        en["Phrases_ExitRoleplay"] = "Exit Practice";
        en["Phrases_RoleplayPromptHeader"] = "Listen to the Prompt (Speaker A)";
        en["Phrases_RoleplayYourTurn"] = "Your Response Turn (Speak aloud or draft Speaker B reply)";
        en["Phrases_RoleplayYourTurnPlaceholder"] = "Optional: type your spoken response draft before revealing the model answer...";
        en["Phrases_RoleplayReveal"] = "Reveal Model Response & Key Phrases";
        en["Phrases_RoleplayModelResponse"] = "Natural Native Model Response (Speaker B)";
        en["Phrases_RoleplayCompletedTitle"] = "Roleplay practice session complete!";
        en["Phrases_RoleplayEmpty"] = "No phrases match your current filter for Roleplay practice.";

        // Editor Dialog Keys
        en["Phrases_AddTitle"] = "Add Conversation Phrase";
        en["Phrases_EditTitle"] = "Edit Conversation Phrase";
        en["Phrases_QuickTemplates"] = "Context Quick Templates";
        en["Phrases_SelectTemplateHint"] = "Pick a starter scenario template...";
        en["Phrases_ApplyTemplate"] = "Apply";
        en["Phrases_CategoryLabel"] = "Scenario / Category";
        en["Phrases_ContextTagLabel"] = "Context Tag";
        en["Phrases_ContextTagPlaceholder"] = "e.g. Client Meeting, Airport Gate, Part 3...";
        en["Phrases_CefrLabel"] = "CEFR Level";
        en["Phrases_RegisterLabel"] = "Register / Tone";
        en["Phrases_ExamTargetLabel"] = "Exam Focus";
        en["Phrases_PromptSentenceLabel"] = "Prompt Sentence (Speaker A) *";
        en["Phrases_PromptSentencePlaceholder"] = "Enter the incoming question or prompt in English...";
        en["Phrases_PromptTranslationLabel"] = "Prompt Translation (VI)";
        en["Phrases_PromptTranslationPlaceholder"] = "Vietnamese translation of prompt...";
        en["Phrases_SampleResponseLabel"] = "Sample Response (Speaker B) *";
        en["Phrases_SampleResponsePlaceholder"] = "Enter the natural English reply...";
        en["Phrases_ResponseTranslationLabel"] = "Response Translation (VI)";
        en["Phrases_ResponseTranslationPlaceholder"] = "Vietnamese translation of response...";
        en["Phrases_KeyPhrasesLabel"] = "Key Phrases (semicolon-separated)";
        en["Phrases_KeyPhrasesPlaceholder"] = "e.g. on the same page; walk through; deliverable";
        en["Phrases_VariationPlaceholder"] = "Optional alternative phrasing...";
        en["Phrases_CommonMistakesPlaceholder"] = "Common Vietnamese L1 transfer errors to avoid...";
        en["Phrases_AdditionalNotesPlaceholder"] = "Optional usage tips or follow-up questions...";
        en["Phrases_MarkFavorite"] = "Mark as favorite phrase";
        en["Phrases_ValidationRequiredTitle"] = "Missing Required Fields";
        en["Phrases_ValidationRequiredMsg"] = "Please provide Prompt Sentence, Sample Response, and their Vietnamese translations.";

        // Feedback, Confirmations & Import/Export
        en["Phrases_SaveSuccess"] = "Conversation phrase saved successfully.";
        en["Phrases_DeleteSuccess"] = "Conversation phrase deleted.";
        en["Phrases_Copied"] = "Copied to clipboard.";
        en["Phrases_EnqueuedReview"] = "Phrase added to SM-2 spaced repetition queue.";
        en["Phrases_DeleteConfirmTitle"] = "Delete Conversation Phrase";
        en["Phrases_DeleteConfirmMsg"] = "Are you sure you want to delete this phrase:\n\"{0}\"?";
        en["Phrases_ImportConflictTitle"] = "Duplicate Handling on Import";
        en["Phrases_ImportConflictMsg"] = "When an imported prompt already exists, how should conflicts be resolved?";
        en["Phrases_ImportSkipDuplicates"] = "Skip duplicates";
        en["Phrases_ImportOverwriteDuplicates"] = "Overwrite existing";
        en["Phrases_ImportSummaryFormat"] = "Import finished: Added {0}, Updated {1}, Skipped {2}.";
        en["Phrases_ImportTooLarge"] = "File exceeds the 20 MB security import limit.";
        en["Phrases_ExportSuccessTitle"] = "Export Successful";
        en["Phrases_ExportSuccessMsg"] = "Exported safely to:\n{0}";
        en["Phrases_ErrorLoad"] = "Failed to load phrases";
        en["Phrases_ErrorSave"] = "Failed to save phrase";
        en["Phrases_ErrorDelete"] = "Failed to delete phrase";
        en["Phrases_ErrorAudio"] = "Audio playback failed";
        en["Phrases_ErrorImport"] = "Import failed";
        en["Phrases_ErrorExport"] = "Export failed";
    }
}
