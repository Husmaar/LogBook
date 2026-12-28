class HtmlModule {
    ellipsis(htmlText, maxLetters) {
        const text = this.removeHtmlTags(htmlText);
        if (text.length <= maxLetters + 3) {
            return text;
        }

        const htmlTextArr = text.split("");
        while (htmlTextArr[maxLetters--] !== " ") {
        }

        let result = "";
        for (let i = 0; i < maxLetters + 1; i++) {
            result += htmlTextArr[i];
        }

        return `${result}...`;
    }

    removeHtmlTags(htmlText) {
        const regex = /(<([^>]+)>)/ig;
        return htmlText.replace(regex, "");
    }

    escape(text) {
        return String(text ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    minify(html) {
        if (!html) {
            return "";
        }

        let result = html.replace(/\n/g, " ")
            .replace(/\r/g, " ")
            .replace(/\t/g, " ");

        const pattern = "  ";
        const regExp = new RegExp(pattern, "g");
        while (result.indexOf(pattern) !== -1) {
            result = result.replace(regExp, " ");
        }

        result = result.replace(/\s+$/g, "");
        result = result.replace(/^\s+/g, "");

        return result;
    }
}

const Html = new HtmlModule();

export default Html;

