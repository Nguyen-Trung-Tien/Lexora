namespace Lexora.Presentation.Services;

public partial class LocalizationService
{
    private static void RegisterKnowledgeGraph(Dictionary<string, string> vi, Dictionary<string, string> en)
    {
        // ==========================================
        // KnowledgeGraph — vi-VN (Tiếng Việt)
        // ==========================================
        vi["KnowledgeGraph_Title"] = "Mạng lưới Ngữ nghĩa Từ vựng";
        vi["KnowledgeGraph_Subtitle"] = "Khám phá các mối liên kết đồng nghĩa, trái nghĩa, họ từ và cụm từ kết hợp";
        vi["KnowledgeGraph_SearchPlaceholder"] = "Tìm kiếm từ để hiển thị mạng lưới liên kết...";
        vi["KnowledgeGraph_CatalogHeader"] = "Danh mục Từ vựng";
        vi["KnowledgeGraph_CatalogSubtitle"] = "Chọn từ để trực quan hóa mạng liên kết ngữ nghĩa";
        vi["KnowledgeGraph_SearchInCatalog"] = "Tìm khái niệm trong kho...";
        vi["KnowledgeGraph_FilterAll"] = "Tất cả";
        vi["KnowledgeGraph_RecommendButton"] = "Gợi ý khám phá";
        vi["KnowledgeGraph_RecommendTitle"] = "Từ đề xuất khám phá mạng nghĩa";
        vi["KnowledgeGraph_RecommendSubtitle"] = "Các từ cốt lõi với cấu trúc liên kết và họ từ phong phú";
        vi["KnowledgeGraph_HistoryBack"] = "Quay lại từ trước";
        vi["KnowledgeGraph_VisualGraphMode"] = "Bản đồ Mạng lưới";
        vi["KnowledgeGraph_CardsListMode"] = "Thẻ Liên kết";
        vi["KnowledgeGraph_InspectDetails"] = "Chi tiết Nút Liên kết";
        vi["KnowledgeGraph_ViewInVocab"] = "Xem trong Kho từ";
        vi["KnowledgeGraph_PagingItemsFormat"] = "Hiển thị {0} - {1} trong {2} từ";
        vi["KnowledgeGraph_ExampleSentence"] = "Câu ví dụ thực tế";
        vi["KnowledgeGraph_SynonymsTab"] = "Đồng nghĩa";
        vi["KnowledgeGraph_AntonymsTab"] = "Trái nghĩa";
        vi["KnowledgeGraph_FamilyTab"] = "Họ từ";
        vi["KnowledgeGraph_CollocationsTab"] = "Cụm từ";
        vi["KnowledgeGraph_TopicTab"] = "Cùng chủ đề";
        vi["KnowledgeGraph_AllTab"] = "Tất cả ({0})";
        vi["KnowledgeGraph_PivotToNode"] = "Tập trung mạng lưới vào từ này";
        vi["KnowledgeGraph_Pivot"] = "Tập trung";
        vi["KnowledgeGraph_CoreConcept"] = "Khái niệm trung tâm";
        vi["KnowledgeGraph_Generating"] = "Đang khởi tạo mạng lưới ngữ nghĩa...";
        vi["KnowledgeGraph_Connections"] = "liên kết ngữ nghĩa";
        vi["KnowledgeGraph_SmartImport"] = "Nhập thông minh";
        vi["KnowledgeGraph_Export"] = "Xuất đồ thị";
        vi["KnowledgeGraph_ExportJson"] = "Xuất JSON Đồ thị (.json)";
        vi["KnowledgeGraph_ExportCsv"] = "Xuất Bảng tính Quan hệ (.csv)";
        vi["KnowledgeGraph_ExportMarkdown"] = "Xuất Markdown Mindmap (.md)";
        vi["KnowledgeGraph_TermCopied"] = "Đã sao chép từ '{0}' vào bộ nhớ tạm";
        vi["KnowledgeGraph_MeaningCopied"] = "Đã sao chép nghĩa: {0}";
        vi["KnowledgeGraph_CopyMeaning"] = "Sao chép nghĩa";
        vi["KnowledgeGraph_MultipleMeanings"] = "Các tầng nghĩa khác:";
        vi["KnowledgeGraph_ExportSuccess"] = "Đã xuất đồ thị tri thức sang '{0}' thành công!";
        vi["KnowledgeGraph_CopyTerm"] = "Sao chép từ";
        vi["KnowledgeGraph_ZoomIn"] = "Phóng to";
        vi["KnowledgeGraph_ZoomOut"] = "Thu nhỏ";
        vi["KnowledgeGraph_ResetZoom"] = "Đặt lại tỉ lệ";
        // Smart Import Knowledge Graph
        vi["KnowledgeGraph_Import_Title"] = "Nhập thông minh — Mạng lưới Ngữ nghĩa";
        vi["KnowledgeGraph_Import_Step1"] = "Nguồn dữ liệu";
        vi["KnowledgeGraph_Import_Step2"] = "Xem trước & Kiểm tra";
        vi["KnowledgeGraph_Import_Step3"] = "Kết quả";
        vi["KnowledgeGraph_Import_Description"] = "Nhập các liên kết ngữ nghĩa (đồng nghĩa, trái nghĩa, họ từ, collocation) từ tệp JSON hoặc bảng CSV để mở rộng mạng lưới tri thức Lexora.";
        vi["KnowledgeGraph_Import_ModeFile"] = "Chọn tệp (.json, .csv)";
        vi["KnowledgeGraph_Import_ModePaste"] = "Dán trực tiếp văn bản";
        vi["KnowledgeGraph_Import_NoFileSelected"] = "Chưa chọn tệp dữ liệu";
        vi["KnowledgeGraph_Import_Browse"] = "Duyệt tệp tin trên máy...";
        vi["KnowledgeGraph_Import_DataFormat"] = "Định dạng dữ liệu:";
        vi["KnowledgeGraph_Import_PasteSample"] = "Dán dữ liệu mẫu";
        vi["KnowledgeGraph_Import_Placeholder"] = "Dán nội dung JSON hoặc CSV vào đây...";
        vi["KnowledgeGraph_Import_AutoCreateTitle"] = "Tự động tạo từ vựng mới nếu chưa có trong từ điển";
        vi["KnowledgeGraph_Import_AutoCreateDesc"] = "Tạo các thẻ từ vựng với định nghĩa liên kết để hiển thị ngay trên đồ thị";
        vi["KnowledgeGraph_Import_SummaryTotal"] = "Tổng số liên kết";
        vi["KnowledgeGraph_Import_SummaryValid"] = "Hợp lệ";
        vi["KnowledgeGraph_Import_SummaryMissing"] = "Từ mới cần tạo";
        vi["KnowledgeGraph_Import_PreviewHeader"] = "Danh sách liên kết được phát hiện:";
        vi["KnowledgeGraph_Import_SuccessTitle"] = "Nhập dữ liệu đồ thị thành công!";
        vi["KnowledgeGraph_Import_ResRelations"] = "Số quan hệ ngữ nghĩa đã liên kết:";
        vi["KnowledgeGraph_Import_ResUpdated"] = "Số từ vựng đã cập nhật ghi chú:";
        vi["KnowledgeGraph_Import_ResCreated"] = "Số từ vựng mới đã tạo:";
        vi["KnowledgeGraph_Import_BtnNext"] = "Tiếp tục kiểm tra";
        vi["KnowledgeGraph_Import_BtnImport"] = "Nhập vào Đồ thị";
        vi["KnowledgeGraph_Import_BtnBack"] = "Quay lại";
        vi["KnowledgeGraph_Import_BtnCancel"] = "Hủy bỏ";
        vi["KnowledgeGraph_Import_BtnFinish"] = "Hoàn tất";
        vi["KnowledgeGraph_Import_ErrEmpty"] = "Vui lòng nhập nội dung JSON/CSV hoặc chọn tệp để tiếp tục.";
        vi["KnowledgeGraph_Import_ErrNoValid"] = "Không phát hiện được quan hệ ngữ nghĩa nào hợp lệ trong dữ liệu nhập.";
        vi["KnowledgeGraph_SemanticGraph"] = "Mạng lưới ngữ nghĩa";
        vi["KnowledgeGraph_SameCefr"] = "Cùng CEFR";
        vi["KnowledgeGraph_NoConnectionsDesc"] = "Từ này chưa có liên kết ngữ nghĩa nào cho bộ lọc hiện tại. Hãy thêm liên kết hoặc dùng Nhập thông minh.";

        // ==========================================
        // KnowledgeGraph — en-US (English)
        // ==========================================
        en["KnowledgeGraph_Title"] = "Vocabulary Knowledge Graph";
        en["KnowledgeGraph_Subtitle"] = "Explore semantic relationships: synonyms, antonyms, word families, and collocations";
        en["KnowledgeGraph_SearchPlaceholder"] = "Search word to explore semantic graph...";
        en["KnowledgeGraph_CatalogHeader"] = "Vocabulary Concepts";
        en["KnowledgeGraph_CatalogSubtitle"] = "Select a concept to visualize its semantic relationship network";
        en["KnowledgeGraph_SearchInCatalog"] = "Search concepts...";
        en["KnowledgeGraph_FilterAll"] = "All";
        en["KnowledgeGraph_RecommendButton"] = "Smart Recommendations";
        en["KnowledgeGraph_RecommendTitle"] = "Recommended Concepts to Explore";
        en["KnowledgeGraph_RecommendSubtitle"] = "High-value core concepts with rich relationship networks";
        en["KnowledgeGraph_HistoryBack"] = "Back to previous";
        en["KnowledgeGraph_VisualGraphMode"] = "Visual Graph";
        en["KnowledgeGraph_CardsListMode"] = "Connections List";
        en["KnowledgeGraph_InspectDetails"] = "Node Details";
        en["KnowledgeGraph_ViewInVocab"] = "View in Vocabulary";
        en["KnowledgeGraph_PagingItemsFormat"] = "Showing {0} - {1} of {2} concepts";
        en["KnowledgeGraph_ExampleSentence"] = "Example Sentence";
        en["KnowledgeGraph_SynonymsTab"] = "Synonyms";
        en["KnowledgeGraph_AntonymsTab"] = "Antonyms";
        en["KnowledgeGraph_FamilyTab"] = "Word Family";
        en["KnowledgeGraph_CollocationsTab"] = "Collocations";
        en["KnowledgeGraph_TopicTab"] = "Topic Cluster";
        en["KnowledgeGraph_AllTab"] = "All ({0})";
        en["KnowledgeGraph_PivotToNode"] = "Pivot graph to this word";
        en["KnowledgeGraph_Pivot"] = "Pivot";
        en["KnowledgeGraph_CoreConcept"] = "Core Concept";
        en["KnowledgeGraph_Generating"] = "Generating semantic graph...";
        en["KnowledgeGraph_Connections"] = "semantic connections";
        en["KnowledgeGraph_SmartImport"] = "Smart Import";
        en["KnowledgeGraph_Export"] = "Export Graph";
        en["KnowledgeGraph_ExportJson"] = "Export JSON Graph (.json)";
        en["KnowledgeGraph_ExportCsv"] = "Export CSV Relations (.csv)";
        en["KnowledgeGraph_ExportMarkdown"] = "Export Markdown Mindmap (.md)";
        en["KnowledgeGraph_TermCopied"] = "Copied '{0}' to clipboard";
        en["KnowledgeGraph_MeaningCopied"] = "Copied definition: {0}";
        en["KnowledgeGraph_CopyMeaning"] = "Copy Definition";
        en["KnowledgeGraph_MultipleMeanings"] = "Other Meanings:";
        en["KnowledgeGraph_ExportSuccess"] = "Knowledge graph exported to '{0}' successfully!";
        en["KnowledgeGraph_CopyTerm"] = "Copy Term";
        en["KnowledgeGraph_ZoomIn"] = "Zoom In";
        en["KnowledgeGraph_ZoomOut"] = "Zoom Out";
        en["KnowledgeGraph_ResetZoom"] = "Reset Scale";
        // Smart Import Knowledge Graph
        en["KnowledgeGraph_Import_Title"] = "Smart Import — Semantic Knowledge Graph";
        en["KnowledgeGraph_Import_Step1"] = "Data Source";
        en["KnowledgeGraph_Import_Step2"] = "Preview & Validation";
        en["KnowledgeGraph_Import_Step3"] = "Results";
        en["KnowledgeGraph_Import_Description"] = "Import semantic relationships (synonyms, antonyms, word families, collocations) from JSON or CSV to expand the Lexora knowledge graph.";
        en["KnowledgeGraph_Import_ModeFile"] = "Choose file (.json, .csv)";
        en["KnowledgeGraph_Import_ModePaste"] = "Paste raw text";
        en["KnowledgeGraph_Import_NoFileSelected"] = "No file selected";
        en["KnowledgeGraph_Import_Browse"] = "Browse files...";
        en["KnowledgeGraph_Import_DataFormat"] = "Data format:";
        en["KnowledgeGraph_Import_PasteSample"] = "Paste sample data";
        en["KnowledgeGraph_Import_Placeholder"] = "Paste JSON or CSV content here...";
        en["KnowledgeGraph_Import_AutoCreateTitle"] = "Automatically create new words if missing from vocabulary";
        en["KnowledgeGraph_Import_AutoCreateDesc"] = "Create vocabulary cards with linked definitions to immediately render in graph";
        en["KnowledgeGraph_Import_SummaryTotal"] = "Total Relationships";
        en["KnowledgeGraph_Import_SummaryValid"] = "Valid";
        en["KnowledgeGraph_Import_SummaryMissing"] = "New Words to Create";
        en["KnowledgeGraph_Import_PreviewHeader"] = "Detected Relationships List:";
        en["KnowledgeGraph_Import_SuccessTitle"] = "Knowledge Graph imported successfully!";
        en["KnowledgeGraph_Import_ResRelations"] = "Semantic relationships linked:";
        en["KnowledgeGraph_Import_ResUpdated"] = "Vocabulary entries updated:";
        en["KnowledgeGraph_Import_ResCreated"] = "New vocabulary words created:";
        en["KnowledgeGraph_Import_BtnNext"] = "Continue to Preview";
        en["KnowledgeGraph_Import_BtnImport"] = "Import to Graph";
        en["KnowledgeGraph_Import_BtnBack"] = "Back";
        en["KnowledgeGraph_Import_BtnCancel"] = "Cancel";
        en["KnowledgeGraph_Import_BtnFinish"] = "Finish";
        en["KnowledgeGraph_Import_ErrEmpty"] = "Please provide JSON/CSV content or select a file to continue.";
        en["KnowledgeGraph_Import_ErrNoValid"] = "No valid semantic relationships found in the imported data.";
        en["KnowledgeGraph_SemanticGraph"] = "Semantic Knowledge Graph";
        en["KnowledgeGraph_SameCefr"] = "Same CEFR";
        en["KnowledgeGraph_NoConnectionsDesc"] = "This word has no semantic connections for the current filter yet. Add links or use Smart Import.";
    }
}
