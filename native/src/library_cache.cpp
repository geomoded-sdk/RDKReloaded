#include "rdk/library.h"

namespace rdk {

std::vector<LibraryEntry> InMemoryLibraryCache::load() const { return entries_; }

bool InMemoryLibraryCache::save(const std::vector<LibraryEntry>& entries, std::string* error) {
    entries_ = entries;
    if (error) error->clear();
    return true;
}

} // namespace rdk
