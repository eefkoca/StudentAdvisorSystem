namespace StudentAdvisorSystem.Services
{
    public interface IFileStorage
    {
        Task<string> SaveAsync(Stream content, string extension);
        Stream? OpenRead(string storedName);
    }

    // Stores uploads outside wwwroot so files are only reachable through an access-checked action.
    public class LocalFileStorage : IFileStorage
    {
        private readonly string _root;

        public LocalFileStorage(string root)
        {
            _root = root;
            Directory.CreateDirectory(_root);
        }

        public async Task<string> SaveAsync(Stream content, string extension)
        {
            var name = $"{Guid.NewGuid():N}{extension}";
            await using var file = File.Create(Path.Combine(_root, name));
            await content.CopyToAsync(file);
            return name;
        }

        public Stream? OpenRead(string storedName)
        {
            var safe = Path.GetFileName(storedName);
            var path = Path.Combine(_root, safe);
            return File.Exists(path) ? File.OpenRead(path) : null;
        }
    }
}
