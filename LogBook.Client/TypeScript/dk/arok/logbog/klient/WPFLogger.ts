class WPFLoggerModule {
    log(msg) {
        if (window.external && "LogToFile" in window.external) {
            try {
                window.external.LogToFile(msg);
            } catch (err) {
                console.log(err);
                console.log("external:", window.external);
            }
        }
    }
}

const WPFLogger = new WPFLoggerModule();

export default WPFLogger;