using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using MovieTicket.Data.ViewModels.Index;

namespace MovieTicket.Infrastructure
{
    [HtmlTargetElement("div", Attributes = "page-model")]
    public class PageLinkTagHelper : TagHelper
    {
        private IUrlHelperFactory urlHelperFactory;

        public PageLinkTagHelper(IUrlHelperFactory helperFactory)
        {
            urlHelperFactory = helperFactory;
        }

        [ViewContext]
        [HtmlAttributeNotBound]
        public ViewContext ViewContext { get; set; } = null!;
        public PagingInfo PageModel { get; set; } = null!;
        public string PageAction { get; set; } = string.Empty;

        public bool PageClassesEnabled { get; set; } = false;
        public string PageClass { get; set; } = string.Empty;
        public string PageClassNormal { get; set; } = string.Empty;
        public string PageClassSelected { get; set; } = string.Empty;

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            if (ViewContext == null || PageModel == null || PageModel.TotalPages <= 1)
                return;

            IUrlHelper urlHelper = urlHelperFactory.GetUrlHelper(ViewContext);

            int total = PageModel.TotalPages;
            int current = PageModel.CurrentPage;

            // Số nút trang tối đa hiển thị (ví dụ: 5 nút)
            int pageDisplayLimit = 5;
            int pagesToShowAroundCurrent = (pageDisplayLimit - 1) / 2; // = 2

            // 1. Xác định phạm vi nút trang hiển thị (StartPage, EndPage)
            int startPage = current - pagesToShowAroundCurrent;
            int endPage = current + pagesToShowAroundCurrent;

            // Xử lý tràn (Overflow) ở đầu (khi CurrentPage gần 1)
            if (startPage < 1)
            {
                endPage += (1 - startPage);
                startPage = 1;
            }

            // Xử lý tràn (Overflow) ở cuối (khi CurrentPage gần TotalPages)
            if (endPage > total)
            {
                startPage -= (endPage - total);
                endPage = total;
            }

            // Đảm bảo StartPage không nhỏ hơn 1 sau khi điều chỉnh
            if (startPage < 1) startPage = 1;


            // BẮT ĐẦU RENDER NÚT

            // Chuyển đổi output TagName thành "div"
            output.TagName = "div";

            // Hàm tạo nút
            Action<int, string, bool> appendPageLink = (pageNumber, text, isSelected) =>
            {
                TagBuilder tag = new TagBuilder("a");
                tag.Attributes["href"] = urlHelper.Action(PageAction, new { page = pageNumber });

                if (PageClassesEnabled)
                {
                    tag.AddCssClass(PageClass);
                    tag.AddCssClass(isSelected ? PageClassSelected : PageClassNormal);
                }
                tag.InnerHtml.Append(text);
                output.Content.AppendHtml(tag);
            };

            // Hàm tạo dấu "..."
            Action appendDots = () =>
            {
                TagBuilder dots = new TagBuilder("span");
                // Thêm class để dấu ... trông giống nút nhưng không click được
                if (PageClassesEnabled)
                {
                    dots.AddCssClass(PageClass);
                    dots.AddCssClass("text-muted"); // Có thể thêm class khác
                }
                dots.InnerHtml.Append(" ... ");
                output.Content.AppendHtml(dots);
            };


            // 2. Nút "First"
            if (current > 1)
            {
                appendPageLink(1, "« First", false);
            }

            // 3. Nút trang 1 và dấu "..." (nếu cần)
            if (startPage > 1)
            {
                // Hiển thị nút trang 1 nếu nó không nằm trong phạm vi hiển thị
                if (startPage > 1)
                {
                    appendPageLink(1, "1", false);
                }
                // Dấu ...
                if (startPage > 2)
                {
                    appendDots();
                }
            }

            // 4. Các nút trang ở giữa
            for (int i = startPage; i <= endPage; i++)
            {
                appendPageLink(i, i.ToString(), i == current);
            }

            // 5. Dấu "..." và nút trang cuối (nếu cần)
            if (endPage < total)
            {
                // Dấu ...
                if (endPage < total - 1)
                {
                    appendDots();
                }

                // Hiển thị nút trang cuối (nếu nó không nằm trong phạm vi hiển thị)
                if (endPage < total)
                {
                    appendPageLink(total, total.ToString(), false);
                }
            }

            // 6. Nút "Last"
            if (current < total)
            {
                appendPageLink(total, "Last »", false);
            }
        }
    }
}