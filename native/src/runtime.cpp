#include "rdk/runtime.h"

namespace rdk {

ScanReport Runtime::refresh_library(const IStorageProvider& storage, const DiscoveryOptions& options) {
    return discovery_.scan(storage, options, &cache_, &library_);
}

bool Runtime::initialize_plugins(std::vector<std::string>* errors) { return plugins_.initialize_all(errors); }

} // namespace rdk
